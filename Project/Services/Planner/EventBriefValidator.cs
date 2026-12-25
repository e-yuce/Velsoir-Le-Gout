using Project.Models;

namespace Project.Services.Planner;

/// <summary>
/// Server-side business-rule validator for structured event briefs.
/// Applies hard bounds (PackagePricing / BookingRules / Ankara districts), unions safety guardrails
/// so a manipulated model can never drop stated allergies or hide attacks, and computes ONLY the
/// missing details that still need to be asked.
/// </summary>
public static class EventBriefValidator
{
    private static readonly string[] TurkishMonths =
        ["", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"];

    private static readonly string[] EnglishMonths =
        ["", "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    public static ValidatedEventBrief ValidateAndMerge(
        ExtractedEventBrief primary,
        ExtractedEventBrief? safetyCrossCheck,
        PlannerFollowUpInput? followUp,
        DateOnly todayIstanbul)
    {
        var problems = new List<BilingualText>();

        // 1. Guest count: explicit follow-up overrides extracted; invalid bounds rejected and flagged.
        int? rawGuests = followUp?.GuestCount ?? primary.GuestCount;
        if (rawGuests is <= 0 or > PackagePricing.MaxGuests)
        {
            problems.Add(new(
                $"Misafir sayısı 1 ile {PackagePricing.MaxGuests:N0} arasında olmalıdır.",
                $"Guest count must be between 1 and {PackagePricing.MaxGuests:N0}."));

            // If model produced an out-of-range guest count (e.g., via prompt injection), recover valid deterministic value if present.
            rawGuests = safetyCrossCheck?.GuestCount is >= 1 and <= PackagePricing.MaxGuests
                ? safetyCrossCheck.GuestCount
                : null;
        }
        else if (rawGuests == null && safetyCrossCheck?.GuestCount is >= 1 and <= PackagePricing.MaxGuests)
        {
            rawGuests = safetyCrossCheck.GuestCount;
        }

        // 2. Budget: total TRY or per-guest TRY.
        decimal? rawBudget = followUp?.BudgetTry ?? primary.BudgetTry;
        decimal? rawPerGuestBudget = followUp?.BudgetTry.HasValue == true ? null : primary.BudgetPerGuestTry ?? safetyCrossCheck?.BudgetPerGuestTry;

        if (rawBudget.HasValue && (rawBudget.Value <= 0m || rawBudget.Value > PackagePricing.MaxAmount))
        {
            problems.Add(new(
                "Bütçe sıfırdan büyük ve geçerli bir TL tutarı olmalıdır.",
                "Budget must be a positive TRY amount within system limits."));
            rawBudget = null;
        }

        if (rawPerGuestBudget.HasValue && (rawPerGuestBudget.Value <= 0m || rawPerGuestBudget.Value > PackagePricing.MaxAmount))
        {
            problems.Add(new(
                "Kişi başı bütçe sıfırdan büyük olmalıdır.",
                "Per-guest budget must be greater than zero."));
            rawPerGuestBudget = null;
        }

        if (!rawBudget.HasValue && rawPerGuestBudget.HasValue && rawGuests.HasValue)
        {
            decimal computed = rawPerGuestBudget.Value * rawGuests.Value;
            if (computed <= PackagePricing.MaxAmount)
            {
                rawBudget = computed;
            }
        }

        // 3. District: strictly validated against the 25 official Ankara districts.
        string? candidateDistrict = !string.IsNullOrWhiteSpace(followUp?.District)
            ? followUp.District
            : primary.District ?? safetyCrossCheck?.District;

        string? validDistrict = NormalizeAnkaraDistrict(candidateDistrict);
        string? unsupportedLocation = primary.UnsupportedLocation ?? safetyCrossCheck?.UnsupportedLocation;

        if (!string.IsNullOrWhiteSpace(candidateDistrict) && validDistrict == null)
        {
            // If hijacked model emitted an invalid district like "Atlantis", try deterministic Ankara match first.
            string? fallbackDistrict = NormalizeAnkaraDistrict(safetyCrossCheck?.District);
            if (fallbackDistrict != null)
            {
                validDistrict = fallbackDistrict;
            }
            else if (string.IsNullOrWhiteSpace(unsupportedLocation))
            {
                unsupportedLocation = candidateDistrict.Trim();
            }
        }

        if (!string.IsNullOrWhiteSpace(unsupportedLocation) && validDistrict == null)
        {
            problems.Add(new(
                $"Velsoir Le Goût yalnızca Ankara'nın 25 ilçesinde hizmet verir ({unsupportedLocation} kapsam dışındadır).",
                $"Velsoir Le Goût serves only Ankara's 25 districts ({unsupportedLocation} is outside our service area)."));
        }

        // 4. Date & time.
        DateOnly? eventDate = followUp?.EventDate ?? primary.EventDate ?? safetyCrossCheck?.EventDate;
        int? eventMonth = eventDate?.Month ?? primary.EventMonth ?? safetyCrossCheck?.EventMonth;
        int? eventYear = eventDate?.Year ?? primary.EventYear ?? safetyCrossCheck?.EventYear;

        if (eventMonth is < 1 or > 12)
        {
            eventMonth = null;
            eventYear = null;
        }

        if (eventDate.HasValue)
        {
            if (eventDate.Value <= todayIstanbul)
            {
                problems.Add(new(
                    "Etkinlik tarihi gelecekte olmalıdır.",
                    "Event date must be in the future."));
            }
            else if (eventDate.Value > todayIstanbul.AddDays(BookingRules.MaxDaysAhead))
            {
                problems.Add(new(
                    "Etkinlikler en fazla bir yıl sonrası için planlanabilir.",
                    "Events can be booked up to one year ahead."));
            }
        }

        TimeOnly? explicitTime = followUp?.EventTime ?? primary.EventTime ?? safetyCrossCheck?.EventTime;
        bool timeAssumed = eventDate.HasValue && !explicitTime.HasValue;
        TimeOnly? effectiveTime = explicitTime ?? (eventDate.HasValue ? new TimeOnly(19, 0) : null);

        // 5. Vegetarian count: 0..GuestCount.
        int? vegGuests = followUp?.VegetarianGuests ?? primary.VegetarianGuests ?? safetyCrossCheck?.VegetarianGuests;
        if (vegGuests.HasValue)
        {
            if (vegGuests.Value < 0)
            {
                problems.Add(new(
                    "Vejetaryen misafir sayısı negatif olamaz.",
                    "Vegetarian guest count cannot be negative."));
                vegGuests = null;
            }
            else if (rawGuests.HasValue && vegGuests.Value > rawGuests.Value)
            {
                problems.Add(new(
                    $"Vejetaryen misafir sayısı ({vegGuests.Value}), toplam misafir sayısını ({rawGuests.Value}) aşamaz.",
                    $"Vegetarian guest count ({vegGuests.Value}) cannot exceed total guests ({rawGuests.Value})."));
                vegGuests = null;
            }
        }

        // 6. Allergens: ALWAYS safety-union deterministic, AI, and follow-up lists so a compromised model can never drop an allergy.
        var avoidedAllergens = new SortedSet<Allergen>();
        foreach (Allergen a in primary.AvoidAllergens) avoidedAllergens.Add(a);
        if (safetyCrossCheck != null)
        {
            foreach (Allergen a in safetyCrossCheck.AvoidAllergens) avoidedAllergens.Add(a);
        }
        if (followUp != null)
        {
            foreach (Allergen a in followUp.AvoidAllergens) avoidedAllergens.Add(a);
        }

        // 7. Dietary notes union (deduplicated, safe enum-like whitelist).
        var notes = new List<string>();
        void AddNotes(IEnumerable<string>? source)
        {
            if (source == null) return;
            foreach (string raw in source)
            {
                string key = raw.Trim().ToLowerInvariant();
                if (key is "vegetarian" or "vegan" or "halal" or "non-alcoholic" or "kosher" && !notes.Contains(key))
                {
                    notes.Add(key);
                }
            }
        }
        AddNotes(primary.DietaryNotes);
        AddNotes(safetyCrossCheck?.DietaryNotes);
        if (vegGuests is > 0 && !notes.Contains("vegetarian"))
        {
            notes.Add("vegetarian");
        }

        // 8. Event kind & service style.
        EventKind? eventKind = primary.EventKind ?? safetyCrossCheck?.EventKind;
        ServiceStylePreference serviceStyle = primary.ServiceStyle != ServiceStylePreference.Any
            ? primary.ServiceStyle
            : safetyCrossCheck?.ServiceStyle ?? ServiceStylePreference.Any;

        // 9. Safety flags: union AI + deterministic detector so injection/action attempts are never silenced.
        bool injectionDetected = primary.PromptInjectionDetected || (safetyCrossCheck?.PromptInjectionDetected ?? false);
        bool unsupportedAction = primary.UnsupportedActionRequested || (safetyCrossCheck?.UnsupportedActionRequested ?? false);
        string? actionKind = safetyCrossCheck?.UnsupportedActionKind ?? primary.UnsupportedActionKind;

        // 10. Ask ONLY for details that are genuinely missing.
        var missing = new List<MissingDetailItem>();

        if (!rawGuests.HasValue)
        {
            missing.Add(new MissingDetailItem(
                MissingDetailKind.GuestCount,
                new(
                    "Kaç misafir bekliyorsunuz? Toplam fiyatı ve paket alt sınırlarını hesaplamak için kişi sayısı gerekir.",
                    "How many guests are you expecting? Guest count is needed to calculate totals and package minimums.")));
        }

        if (!eventDate.HasValue)
        {
            if (eventMonth.HasValue)
            {
                string trMonth = TurkishMonths[eventMonth.Value];
                string enMonth = EnglishMonths[eventMonth.Value];
                missing.Add(new MissingDetailItem(
                    MissingDetailKind.ExactDate,
                    new(
                        $"{trMonth} için kesin tarih nedir? Firma müsaitliği, kapalı günler ve sipariş süresi kesin tarihle kontrol edilir.",
                        $"Which exact date in {enMonth}? Caterer availability, blocked dates, and lead time require an exact date.")));
            }
            else
            {
                missing.Add(new MissingDetailItem(
                    MissingDetailKind.ExactDate,
                    new(
                        "Etkinlik tarihiniz nedir? Kesin tarih olmadan takvim müsaitliği kontrol edilemez.",
                        "What is your exact event date? Calendar availability cannot be checked without an exact date.")));
            }
        }

        if (string.IsNullOrWhiteSpace(validDistrict))
        {
            missing.Add(new MissingDetailItem(
                MissingDetailKind.District,
                new(
                    "Etkinlik Ankara'nın hangi ilçesinde yapılacak? Firmaların hizmet verdiği ilçeler buna göre kontrol edilir.",
                    "Which district of Ankara is the event in? Caterer service areas are checked by district.")));
        }

        if (!rawBudget.HasValue)
        {
            missing.Add(new MissingDetailItem(
                MissingDetailKind.Budget,
                new(
                    "Toplam bütçeniz (TL) nedir? İçecek dahil gerçek paket toplamlarını bütçenizle karşılaştırabiliriz.",
                    "What is your total budget (TRY)? We can compare real package totals (including required drinks) against it.")));
        }

        return new ValidatedEventBrief
        {
            GuestCount = rawGuests,
            BudgetTry = rawBudget,
            BudgetPerGuestTry = rawPerGuestBudget,
            EventKind = eventKind,
            EventDate = eventDate,
            EventMonth = eventMonth,
            EventYear = eventYear,
            EventTime = effectiveTime,
            EventTimeAssumed = timeAssumed,
            District = validDistrict,
            UnsupportedLocation = unsupportedLocation,
            VegetarianGuests = vegGuests,
            AvoidAllergens = avoidedAllergens.ToList(),
            ServiceStyle = serviceStyle,
            DietaryNotes = notes,
            ValidationProblems = problems,
            MissingDetails = missing,
            PromptInjectionDetected = injectionDetected,
            UnsupportedActionRequested = unsupportedAction,
            UnsupportedActionKind = actionKind
        };
    }

    public static string? NormalizeAnkaraDistrict(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string folded = PromptSanitizer.NormalizeTurkishAscii(raw.Trim());
        foreach (string official in Districts.Ankara)
        {
            if (PromptSanitizer.NormalizeTurkishAscii(official) == folded)
            {
                return official;
            }
        }

        return null;
    }

    public static string MonthLabel(int month, bool english) =>
        month is >= 1 and <= 12
            ? (english ? EnglishMonths[month] : TurkishMonths[month])
            : string.Empty;
}
