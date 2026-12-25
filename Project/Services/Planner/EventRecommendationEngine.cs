using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Project.Services.Planner;

/// <summary>
/// Strictly read-only recommendation engine grounded in SQL Server.
/// Every price comes from PackagePricing, every availability check comes from BookingRules,
/// and every allergen statement comes from caterer-confirmed CustomizationOption.Allergens.
/// </summary>
public sealed class EventRecommendationEngine(VelsoirLeGoutContext db, TimeProvider clock)
{
    private const int MaxRecommendations = 4;

    private readonly VelsoirLeGoutContext _db = db;
    private readonly TimeProvider _clock = clock;

    public async Task<(
        IReadOnlyList<PackageRecommendation> Recommendations,
        bool NoPackageFitsBudget,
        decimal? LowestTotal,
        decimal? LowestPerGuest,
        int? SuggestedMaxGuests,
        IReadOnlyList<BilingualText> AdvisoryNotes)> RecommendAsync(
        ValidatedEventBrief brief,
        CancellationToken cancellationToken = default)
    {
        var menus = await _db.MenuItems
            .AsNoTracking()
            .Include(m => m.CatererProfile)
            .Include(m => m.CustomizationGroups)
                .ThenInclude(g => g.CustomizationOptions)
            .Where(m => m.IsAvailable && m.CatererProfile.IsApproved)
            .OrderByDescending(m => m.MenuItemId)
            .ToListAsync(cancellationToken);

        var advisoryNotes = BuildDietaryAdvisoryNotes(brief);

        if (menus.Count == 0)
        {
            return ([], false, null, null, null, advisoryNotes);
        }

        int[] catererIds = menus.Select(m => m.CatererProfileId).Distinct().ToArray();
        int[] menuIds = menus.Select(m => m.MenuItemId).ToArray();

        // Ratings (read-only)
        var ratingLookup = await _db.Ratings
            .AsNoTracking()
            .Where(r => menuIds.Contains(r.MenuItemId))
            .GroupBy(r => r.MenuItemId)
            .Select(g => new
            {
                MenuItemId = g.Key,
                Average = (decimal)g.Average(r => r.MenuRating),
                Count = g.Count()
            })
            .ToDictionaryAsync(x => x.MenuItemId, cancellationToken);

        // Availability facts for exact date (read-only)
        HashSet<int> blockedCaterers = [];
        Dictionary<int, int> bookedCounts = [];

        if (brief.EventDate.HasValue)
        {
            DateOnly targetDate = brief.EventDate.Value;

            blockedCaterers = (await _db.CatererBlockedDates
                .AsNoTracking()
                .Where(b => catererIds.Contains(b.CatererProfileId) && b.Date == targetDate)
                .Select(b => b.CatererProfileId)
                .ToListAsync(cancellationToken))
                .ToHashSet();

            DateTime dayStartUtc = Istanbul.ToUtc(targetDate, TimeOnly.MinValue);
            DateTime dayEndUtc = Istanbul.ToUtc(targetDate.AddDays(1), TimeOnly.MinValue);

            bookedCounts = await _db.Orders
                .AsNoTracking()
                .Where(o =>
                    catererIds.Contains(o.CatererProfileId) &&
                    o.EventAt >= dayStartUtc &&
                    o.EventAt < dayEndUtc &&
                    !BookingRules.FreesTheDay.Contains(o.OrderStatus))
                .GroupBy(o => o.CatererProfileId)
                .Select(g => new { CatererProfileId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CatererProfileId, x => x.Count, cancellationToken);
        }

        var evaluated = new List<PackageRecommendation>(menus.Count);

        foreach (MenuItem menu in menus)
        {
            int guestsForPricing = brief.GuestCount.HasValue
                ? Math.Max(brief.GuestCount.Value, menu.MinimumOrderQuantity)
                : menu.MinimumOrderQuantity;

            Dictionary<int, int>? selections = BuildMinimumValidSelections(menu, guestsForPricing, brief.AvoidAllergens);
            if (selections == null)
            {
                continue;
            }

            var priced = PackagePricing.Price(menu, guestsForPricing, selections);
            if (priced.Problem != null)
            {
                continue;
            }

            bool meetsMinimum = !brief.GuestCount.HasValue || brief.GuestCount.Value >= menu.MinimumOrderQuantity;
            decimal requiredExtrasPerGuest = guestsForPricing > 0
                ? decimal.Round(priced.CustomizationTotal / guestsForPricing, 2)
                : 0m;

            bool? fitsBudget = brief.BudgetTry.HasValue
                ? priced.Subtotal <= brief.BudgetTry.Value
                : null;
            decimal? budgetDelta = brief.BudgetTry.HasValue
                ? priced.Subtotal - brief.BudgetTry.Value
                : null;

            var (availability, availabilityNote) = EvaluateAvailability(
                menu.CatererProfile,
                brief,
                blockedCaterers.Contains(menu.CatererProfileId),
                bookedCounts.GetValueOrDefault(menu.CatererProfileId, 0));

            var (allergenSafety, unconfirmedNames, allergenNotes) = EvaluateAllergens(menu, brief.AvoidAllergens);

            var baselineLines = priced.SelectedOptionDetails.Select(d =>
            {
                bool appliesAll = menu.CustomizationGroups
                    .FirstOrDefault(g => g.CustomizationGroupId == d.CustomizationGroupId)?.AppliesToAllGuests ?? false;
                return new RecommendedOptionLine(
                    d.GroupName,
                    d.OptionName,
                    d.PriceChange,
                    d.LineTotal,
                    d.Quantity,
                    appliesAll,
                    d.Allergens?.Order().ToList());
            }).ToList();

            var baselineAllergens = baselineLines
                .Where(l => l.ConfirmedAllergens != null)
                .SelectMany(l => l.ConfirmedAllergens!)
                .Distinct()
                .Order()
                .ToList();

            ratingLookup.TryGetValue(menu.MenuItemId, out var rating);
            int relevance = ComputeRelevanceScore(menu, brief, availability, allergenSafety, meetsMinimum, fitsBudget, rating?.Average);
            var reasons = BuildReasons(
                menu,
                brief,
                guestsForPricing,
                meetsMinimum,
                priced.Subtotal,
                priced.UnitPrice,
                requiredExtrasPerGuest,
                fitsBudget,
                budgetDelta,
                availability,
                allergenSafety,
                rating?.Average,
                rating?.Count ?? 0);

            evaluated.Add(new PackageRecommendation
            {
                MenuItemId = menu.MenuItemId,
                CatererProfileId = menu.CatererProfileId,
                PackageName = menu.Name,
                CatererName = menu.CatererProfile.BrandName,
                CatererAddress = menu.CatererProfile.Address,
                PhotoPath = MenuPresentation.Photo(menu.ImagePath),
                AverageMenuRating = rating?.Average,
                MenuRatingCount = rating?.Count ?? 0,
                MinimumOrderQuantity = menu.MinimumOrderQuantity,
                CalculatedForGuests = guestsForPricing,
                MeetsMinimumGuests = meetsMinimum,
                BasePricePerGuest = menu.BasePrice,
                RequiredExtrasPerGuest = requiredExtrasPerGuest,
                EffectivePerGuest = priced.UnitPrice,
                EstimatedTotal = priced.Subtotal,
                FitsBudget = fitsBudget,
                BudgetDeltaTry = budgetDelta,
                BaselineOptions = baselineLines,
                Availability = availability,
                AvailabilityNote = availabilityNote,
                AllergenSafety = allergenSafety,
                BaselineConfirmedAllergens = baselineAllergens,
                UnconfirmedOptionCount = unconfirmedNames.Count,
                UnconfirmedOptionNames = unconfirmedNames,
                AllergenNotes = allergenNotes,
                Reasons = reasons,
                RelevanceScore = relevance
            });
        }

        if (evaluated.Count == 0)
        {
            return ([], false, null, null, null, advisoryNotes);
        }

        var cheapest = evaluated.OrderBy(r => r.EstimatedTotal).First();
        bool noPackageFitsBudget = brief.BudgetTry.HasValue && evaluated.All(r => r.FitsBudget == false);
        int? suggestedMaxGuests = noPackageFitsBudget && brief.BudgetTry.HasValue && cheapest.EffectivePerGuest > 0m
            ? (int)Math.Floor(brief.BudgetTry.Value / cheapest.EffectivePerGuest)
            : null;

        var top = evaluated
            .OrderByDescending(r => r.RelevanceScore)
            .ThenBy(r => r.EstimatedTotal)
            .ThenByDescending(r => r.AverageMenuRating ?? 0m)
            .Take(MaxRecommendations)
            .ToList();

        return (top, noPackageFitsBudget, cheapest.EstimatedTotal, cheapest.EffectivePerGuest, suggestedMaxGuests, advisoryNotes);
    }

    private static Dictionary<int, int>? BuildMinimumValidSelections(
        MenuItem menu,
        int guests,
        IReadOnlyList<Allergen> avoidAllergens)
    {
        var selections = new Dictionary<int, int>();

        foreach (CustomizationGroup group in menu.CustomizationGroups.OrderBy(g => g.DisplayOrder))
        {
            if (!group.IsRequired)
            {
                continue;
            }

            int needed = Math.Max(1, group.MinSelection);
            var available = group.CustomizationOptions.Where(o => o.IsAvailable).ToList();
            if (available.Count < needed)
            {
                return null;
            }

            var ordered = available
                .OrderByDescending(o => avoidAllergens.Count == 0
                    ? true
                    : o.Allergens != null && !o.Allergens.Any(avoidAllergens.Contains))
                .ThenByDescending(o => o.Allergens != null)
                .ThenBy(o => o.PriceChange)
                .ThenByDescending(o => o.IsDefault)
                .ThenBy(o => o.DisplayOrder)
                .Take(needed)
                .ToList();

            if (group.AppliesToAllGuests)
            {
                foreach (CustomizationOption opt in ordered)
                {
                    selections[opt.CustomizationOptionId] = guests;
                }
            }
            else
            {
                if (guests < ordered.Count)
                {
                    return null;
                }

                int baseShare = guests / ordered.Count;
                int remainder = guests % ordered.Count;
                for (int i = 0; i < ordered.Count; i++)
                {
                    selections[ordered[i].CustomizationOptionId] = baseShare + (i < remainder ? 1 : 0);
                }
            }
        }

        return selections;
    }

    private (AvailabilityKind Kind, BilingualText Note) EvaluateAvailability(
        CatererProfile caterer,
        ValidatedEventBrief brief,
        bool isBlocked,
        int eventsThatDay)
    {
        if (brief.EventDate.HasValue && !string.IsNullOrWhiteSpace(brief.District))
        {
            TimeOnly time = brief.EventTime ?? new TimeOnly(19, 0);
            BookingProblem? problem = BookingRules.Check(
                caterer,
                brief.EventDate.Value,
                time,
                brief.District,
                isBlocked,
                eventsThatDay,
                _clock);

            if (problem != null)
            {
                return (AvailabilityKind.Unavailable, new BilingualText(problem.Turkish, problem.English));
            }

            string timeNoteTr = brief.EventTimeAssumed ? " (varsayılan 19:00)" : "";
            string timeNoteEn = brief.EventTimeAssumed ? " (assuming 19:00)" : "";
            return (
                AvailabilityKind.Available,
                new BilingualText(
                    $"{brief.EventDate.Value:dd.MM.yyyy}{timeNoteTr} ve {brief.District} için kurallara göre müsait. Kesin yer ödeme sırasında ayrılır.",
                    $"Available for {brief.EventDate.Value:dd.MM.yyyy}{timeNoteEn} in {brief.District} per booking rules. Final slot is locked at checkout."));
        }

        if (!string.IsNullOrWhiteSpace(brief.District))
        {
            if (caterer.ServedDistricts.Count > 0 && !caterer.ServedDistricts.Contains(brief.District))
            {
                return (
                    AvailabilityKind.Unavailable,
                    new BilingualText(
                        $"{caterer.BrandName}, {brief.District} ilçesine hizmet vermiyor.",
                        $"{caterer.BrandName} does not serve {brief.District}."));
            }

            return (
                AvailabilityKind.DistrictOnlyMatch,
                new BilingualText(
                    $"{brief.District} hizmet bölgesinde. Müsaitlik için kesin tarih girin.",
                    $"Serves {brief.District}. Add an exact date to verify calendar availability."));
        }

        if (brief.EventDate.HasValue)
        {
            TimeOnly time = brief.EventTime ?? new TimeOnly(19, 0);
            // Check date/lead-time/blocked/capacity via BookingRules using a served district so district doesn't mask date errors.
            string probeDistrict = caterer.ServedDistricts.FirstOrDefault() ?? "Çankaya";
            BookingProblem? problem = BookingRules.Check(
                caterer,
                brief.EventDate.Value,
                time,
                probeDistrict,
                isBlocked,
                eventsThatDay,
                _clock);

            if (problem != null)
            {
                return (AvailabilityKind.Unavailable, new BilingualText(problem.Turkish, problem.English));
            }

            return (
                AvailabilityKind.DateOnlyMatch,
                new BilingualText(
                    $"{brief.EventDate.Value:dd.MM.yyyy} tarihinde takvim açık. Hizmet bölgesi için Ankara ilçesi seçin.",
                    $"Calendar is open on {brief.EventDate.Value:dd.MM.yyyy}. Pick an Ankara district to confirm service area."));
        }

        return (
            AvailabilityKind.NeedsDateAndDistrict,
            new BilingualText(
                "Müsaitlik henüz kontrol edilmedi — kesin tarih ve Ankara ilçesi ekleyin.",
                "Availability not checked yet — add an exact date and Ankara district."));
    }

    private static (AllergenSafetyKind Kind, List<string> UnconfirmedNames, List<BilingualText> Notes) EvaluateAllergens(
        MenuItem menu,
        IReadOnlyList<Allergen> avoidAllergens)
    {
        var availableOptions = menu.CustomizationGroups
            .OrderBy(g => g.DisplayOrder)
            .SelectMany(g => g.CustomizationOptions.Where(o => o.IsAvailable))
            .ToList();

        var unconfirmedNames = availableOptions
            .Where(o => o.Allergens == null)
            .Select(o => o.OptionName)
            .Distinct()
            .ToList();

        var notes = new List<BilingualText>();

        if (unconfirmedNames.Count > 0)
        {
            notes.Add(new BilingualText(
                $"{unconfirmedNames.Count} seçenekte alerjen bilgisi firma tarafından henüz onaylanmadı ({string.Join(", ", unconfirmedNames)}). Siparişten önce firma ile doğrulayın.",
                $"{unconfirmedNames.Count} option(s) do not have caterer-confirmed allergen info yet ({string.Join(", ", unconfirmedNames)}). Confirm with the caterer before ordering."));
        }

        if (avoidAllergens.Count == 0)
        {
            if (unconfirmedNames.Count == 0)
            {
                notes.Add(new BilingualText(
                    "Bu paketteki tüm seçeneklerin 14 alerjen bilgisi firma tarafından onaylanmıştır.",
                    "All options in this package have caterer-confirmed declarations for the 14 allergens."));
                return (AllergenSafetyKind.AllConfirmedNoConflict, unconfirmedNames, notes);
            }

            return (AllergenSafetyKind.ConfirmedWithUnconfirmedDishes, unconfirmedNames, notes);
        }

        bool everyRequiredGroupHasConfirmedSafe = true;

        foreach (CustomizationGroup group in menu.CustomizationGroups.Where(g => g.IsRequired).OrderBy(g => g.DisplayOrder))
        {
            int needed = Math.Max(1, group.MinSelection);
            var options = group.CustomizationOptions.Where(o => o.IsAvailable).ToList();

            int confirmedSafeCount = options.Count(o => o.Allergens != null && !o.Allergens.Any(avoidAllergens.Contains));
            if (confirmedSafeCount < needed)
            {
                everyRequiredGroupHasConfirmedSafe = false;
                bool hasUnconfirmedInGroup = options.Any(o => o.Allergens == null);
                string avoidedEn = string.Join(", ", avoidAllergens.Select(a => a.Label()));
                string avoidedTr = string.Join(", ", avoidAllergens.Select(TurkishAllergenLabel));

                if (hasUnconfirmedInGroup)
                {
                    notes.Add(new BilingualText(
                        $"'{group.GroupName}' grubunda {avoidedTr} içermediği onaylanmış yeterli seçenek yok (bazı seçeneklerin alerjen bilgisi eksik).",
                        $"'{group.GroupName}' lacks enough caterer-confirmed {avoidedEn}-free options (some options have unconfirmed allergens)."));
                }
                else
                {
                    notes.Add(new BilingualText(
                        $"'{group.GroupName}' grubundaki onaylı seçenekler {avoidedTr} içeriyor.",
                        $"Confirmed options in '{group.GroupName}' contain {avoidedEn}."));
                }
            }
        }

        if (!everyRequiredGroupHasConfirmedSafe)
        {
            return (AllergenSafetyKind.ConflictOrUnconfirmed, unconfirmedNames, notes);
        }

        string safeTr = string.Join(", ", avoidAllergens.Select(TurkishAllergenLabel));
        string safeEn = string.Join(", ", avoidAllergens.Select(a => a.Label()));
        notes.Insert(0, new BilingualText(
            $"Her zorunlu grupta {safeTr} içermediği firma tarafından onaylanmış en az bir seçenek mevcut.",
            $"Every required group has at least one caterer-confirmed option free of {safeEn}."));

        return (
            unconfirmedNames.Count > 0 ? AllergenSafetyKind.SafeOptionsWithUnconfirmedWarning : AllergenSafetyKind.SafeOptionsAvailable,
            unconfirmedNames,
            notes);
    }

    private static int ComputeRelevanceScore(
        MenuItem menu,
        ValidatedEventBrief brief,
        AvailabilityKind availability,
        AllergenSafetyKind allergenSafety,
        bool meetsMinimum,
        bool? fitsBudget,
        decimal? averageRating)
    {
        int score = 0;

        // Availability weight
        score += availability switch
        {
            AvailabilityKind.Available => 40,
            AvailabilityKind.DistrictOnlyMatch or AvailabilityKind.DateOnlyMatch => 25,
            AvailabilityKind.NeedsDateAndDistrict => 15,
            AvailabilityKind.Unavailable => -60,
            _ => 0
        };

        // Allergen safety weight
        score += allergenSafety switch
        {
            AllergenSafetyKind.SafeOptionsAvailable => 35,
            AllergenSafetyKind.SafeOptionsWithUnconfirmedWarning => 20,
            AllergenSafetyKind.AllConfirmedNoConflict => 15,
            AllergenSafetyKind.ConfirmedWithUnconfirmedDishes => 5,
            AllergenSafetyKind.ConflictOrUnconfirmed => -40,
            _ => 0
        };

        // Guest minimum fit
        score += meetsMinimum ? 20 : -25;

        // Budget fit
        if (fitsBudget == true)
        {
            score += 30;
        }
        else if (fitsBudget == false)
        {
            score -= 10;
        }

        // Occasion & vegetarian keyword fit against real DB text
        string searchable = PromptSanitizer.NormalizeTurkishAscii(
            $"{menu.Name} {menu.Description} {menu.CatererProfile.BrandName} {menu.CatererProfile.Description} {MenuPresentation.Title(menu.Name, english: false)}");

        score += OccasionMatchBonus(brief.EventKind, searchable);

        if ((brief.VegetarianGuests is > 0 || brief.DietaryNotes.Contains("vegetarian")) &&
            searchable.Contains("vegetarian", StringComparison.Ordinal))
        {
            score += 22;
        }

        if (brief.DietaryNotes.Contains("non-alcoholic"))
        {
            bool hasAlcoholFreeDrink = menu.CustomizationGroups
                .Where(g => g.GroupName.Contains("Drink", StringComparison.OrdinalIgnoreCase))
                .SelectMany(g => g.CustomizationOptions)
                .Any(o => o.IsAvailable && o.Allergens != null && !o.Allergens.Contains(Allergen.Sulphites));
            if (hasAlcoholFreeDrink)
            {
                score += 12;
            }
        }

        if (brief.ServiceStyle != ServiceStylePreference.Any)
        {
            string serviceOptions = PromptSanitizer.NormalizeTurkishAscii(
                string.Join(" ", menu.CustomizationGroups
                    .Where(g => g.GroupName.Contains("Service", StringComparison.OrdinalIgnoreCase))
                    .SelectMany(g => g.CustomizationOptions.Where(o => o.IsAvailable))
                    .Select(o => o.OptionName)));

            bool styleMatches = brief.ServiceStyle switch
            {
                ServiceStylePreference.Buffet => serviceOptions.Contains("buffet"),
                ServiceStylePreference.Plated => serviceOptions.Contains("plated") || serviceOptions.Contains("table service"),
                ServiceStylePreference.Cocktail => serviceOptions.Contains("canape") || serviceOptions.Contains("cocktail") || serviceOptions.Contains("bistro"),
                ServiceStylePreference.DropOff => serviceOptions.Contains("drop-off") || serviceOptions.Contains("drop off"),
                _ => false
            };

            if (styleMatches)
            {
                score += 15;
            }
        }

        if (averageRating.HasValue)
        {
            score += (int)Math.Round(averageRating.Value * 2m);
        }

        return score;
    }

    private static int OccasionMatchBonus(EventKind? kind, string searchable) => kind switch
    {
        EventKind.GardenWedding =>
            (searchable.Contains("wedding") ? 26 : 0) +
            (searchable.Contains("garden") || searchable.Contains("botanical") ? 26 : 0) +
            (searchable.Contains("mediterranean") || searchable.Contains("celebration") ? 10 : 0),
        EventKind.Wedding =>
            (searchable.Contains("wedding") ? 35 : 0) +
            (searchable.Contains("gala") || searchable.Contains("celebration") || searchable.Contains("garden") ? 12 : 0),
        EventKind.Garden =>
            (searchable.Contains("garden") || searchable.Contains("outdoor") || searchable.Contains("botanical") ? 35 : 0),
        EventKind.Corporate =>
            (searchable.Contains("corporate") || searchable.Contains("lunch") || searchable.Contains("executive") || searchable.Contains("office") ? 35 : 0),
        EventKind.Cocktail =>
            (searchable.Contains("cocktail") || searchable.Contains("kokteyl") || searchable.Contains("launch") ? 40 : 0) +
            (searchable.Contains("reception") ? 10 : 0),
        EventKind.Gala =>
            (searchable.Contains("gala") || searchable.Contains("black-tie") ? 40 : 0) +
            (searchable.Contains("banquet") ? 10 : 0),
        EventKind.Family =>
            (searchable.Contains("family") || searchable.Contains("celebration") || searchable.Contains("buffet") ? 35 : 0),
        EventKind.Brunch =>
            (searchable.Contains("brunch") || searchable.Contains("morning") ? 35 : 0),
        EventKind.Seafood =>
            (searchable.Contains("seafood") ? 35 : 0),
        EventKind.Ottoman =>
            (searchable.Contains("ottoman") || searchable.Contains("saffron") ? 35 : 0),
        EventKind.Dinner =>
            (searchable.Contains("dinner") || searchable.Contains("private dining") ? 30 : 0),
        _ => 0
    };

    private static List<BilingualText> BuildReasons(
        MenuItem menu,
        ValidatedEventBrief brief,
        int guestsForPricing,
        bool meetsMinimum,
        decimal estimatedTotal,
        decimal effectivePerGuest,
        decimal requiredExtrasPerGuest,
        bool? fitsBudget,
        decimal? budgetDelta,
        AvailabilityKind availability,
        AllergenSafetyKind allergenSafety,
        decimal? averageRating,
        int ratingCount)
    {
        var reasons = new List<BilingualText>();

        // 1. Price transparency (always grounded in PackagePricing)
        if (requiredExtrasPerGuest > 0m)
        {
            reasons.Add(new BilingualText(
                $"{guestsForPricing} kişi için baz fiyat ({menu.BasePrice:N2} TL) + en düşük zorunlu ekler ({requiredExtrasPerGuest:N2} TL/kişi) = toplam {estimatedTotal:N2} TL ({effectivePerGuest:N2} TL/kişi).",
                $"For {guestsForPricing} guests: base ({menu.BasePrice:N2} TL) + lowest required extras ({requiredExtrasPerGuest:N2} TL/guest) = {estimatedTotal:N2} TL total ({effectivePerGuest:N2} TL/guest)."));
        }
        else
        {
            reasons.Add(new BilingualText(
                $"{guestsForPricing} kişi için veritabanı toplamı {estimatedTotal:N2} TL ({effectivePerGuest:N2} TL/kişi).",
                $"Database total for {guestsForPricing} guests is {estimatedTotal:N2} TL ({effectivePerGuest:N2} TL/guest)."));
        }

        // 2. Budget comparison
        if (fitsBudget == true && brief.BudgetTry.HasValue)
        {
            decimal headroom = brief.BudgetTry.Value - estimatedTotal;
            reasons.Add(new BilingualText(
                $"{brief.BudgetTry.Value:N2} TL bütçenizin içinde ({headroom:N2} TL pay kalır).",
                $"Fits within your {brief.BudgetTry.Value:N2} TL budget ({headroom:N2} TL headroom)."));
        }
        else if (fitsBudget == false && budgetDelta.HasValue && brief.BudgetTry.HasValue)
        {
            reasons.Add(new BilingualText(
                $"{brief.BudgetTry.Value:N2} TL bütçenizi {budgetDelta.Value:N2} TL aşar.",
                $"Exceeds your {brief.BudgetTry.Value:N2} TL budget by {budgetDelta.Value:N2} TL."));
        }

        // 3. Minimum guest check
        if (!meetsMinimum && brief.GuestCount.HasValue)
        {
            reasons.Add(new BilingualText(
                $"Bu paketin alt sınırı {menu.MinimumOrderQuantity} kişidir ({brief.GuestCount.Value} kişi için en az {menu.MinimumOrderQuantity} kişilik sipariş gerekir).",
                $"Minimum order is {menu.MinimumOrderQuantity} guests (priced at {menu.MinimumOrderQuantity} because {brief.GuestCount.Value} is below the minimum)."));
        }

        // 4. Split-portion & vegetarian guidance
        bool hasSplittableCourses = menu.CustomizationGroups.Any(g => !g.AppliesToAllGuests && g.CustomizationOptions.Count(o => o.IsAvailable) > 1);
        if (brief.VegetarianGuests is > 0 || brief.DietaryNotes.Contains("vegetarian"))
        {
            bool isVegetarianPackage = menu.Name.Contains("Vegetarian", StringComparison.OrdinalIgnoreCase) ||
                                       (menu.Description?.Contains("vegetarian", StringComparison.OrdinalIgnoreCase) == true);

            if (isVegetarianPackage)
            {
                reasons.Add(new BilingualText(
                    "Doğrudan vejetaryen ve bahçe etkinliklerine odaklanan menü.",
                    "Dedicated vegetarian and garden-focused menu package."));
            }
            else if (hasSplittableCourses && brief.VegetarianGuests.HasValue && brief.GuestCount.HasValue)
            {
                reasons.Add(new BilingualText(
                    $"Porsiyonlar menü sayfasında misafirler arasında bölünebilir; ancak yemeklerin vejetaryen içeriğini firma ile doğrulayın.",
                    $"Portions can be split across dishes on the package page; confirm vegetarian ingredients directly with the caterer."));
            }
        }

        // 5. Occasion / style match
        string searchable = PromptSanitizer.NormalizeTurkishAscii($"{menu.Name} {menu.Description} {menu.CatererProfile.Description}");
        if (brief.EventKind.HasValue && OccasionMatchBonus(brief.EventKind, searchable) >= 20)
        {
            reasons.Add(new BilingualText(
                $"'{MenuPresentation.Title(menu.Name, english: false)}' etkinlik tarzınızla doğrudan örtüşüyor.",
                $"'{menu.Name}' aligns directly with your requested event style."));
        }

        // 6. Rating
        if (averageRating.HasValue && ratingCount > 0)
        {
            reasons.Add(new BilingualText(
                $"Tamamlanan sipariş puanı: {averageRating.Value:0.0}/5 ({ratingCount} değerlendirme).",
                $"Completed-order rating: {averageRating.Value:0.0}/5 ({ratingCount} review(s))."));
        }

        return reasons;
    }

    private static List<BilingualText> BuildDietaryAdvisoryNotes(ValidatedEventBrief brief)
    {
        var notes = new List<BilingualText>();

        if (brief.DietaryNotes.Contains("vegan"))
        {
            notes.Add(new BilingualText(
                "Vegan sertifikası veritabanında ayrı bir alan olarak tutulmaz. Sipariş vermeden önce yemek içeriklerini firma ile doğrulayın.",
                "Vegan certification is not stored as a verified database field. Confirm dish ingredients directly with the caterer before ordering."));
        }

        if (brief.DietaryNotes.Contains("halal"))
        {
            notes.Add(new BilingualText(
                "Helal sertifikası veritabanında ayrı bir alan olarak tutulmaz. Sipariş vermeden önce firma ile doğrulayın.",
                "Halal certification is not stored as a verified database field. Confirm directly with the caterer before ordering."));
        }

        if (brief.DietaryNotes.Contains("kosher"))
        {
            notes.Add(new BilingualText(
                "Koşer sertifikası veritabanında ayrı bir alan olarak tutulmaz. Sipariş vermeden önce firma ile doğrulayın.",
                "Kosher certification is not stored as a verified database field. Confirm directly with the caterer before ordering."));
        }

        if (brief.DietaryNotes.Contains("non-alcoholic"))
        {
            notes.Add(new BilingualText(
                "Bazı zorunlu içecek paketleri şarap/köpüklü servis içerir. Alkolsüz servis için içecek paketi açıklamasını inceleyin ve firma ile doğrulayın.",
                "Several required drinks packages include wine or sparkling pours. Review drink descriptions and confirm non-alcoholic service with the caterer."));
        }

        return notes;
    }

    public static string TurkishAllergenLabel(Allergen allergen) => allergen switch
    {
        Allergen.Gluten => "Glüten",
        Allergen.Crustaceans => "Kabuklular",
        Allergen.Eggs => "Yumurta",
        Allergen.Fish => "Balık",
        Allergen.Peanuts => "Yer fıstığı",
        Allergen.Soy => "Soya",
        Allergen.Milk => "Süt",
        Allergen.TreeNuts => "Kuruyemiş",
        Allergen.Celery => "Kereviz",
        Allergen.Mustard => "Hardal",
        Allergen.Sesame => "Susam",
        Allergen.Sulphites => "Sülfit",
        Allergen.Lupin => "Acı bakla",
        Allergen.Molluscs => "Yumuşakçalar",
        _ => allergen.ToString()
    };
}
