using System.Globalization;
using System.Text.RegularExpressions;
using Project.Models;

namespace Project.Services.Planner;

/// <summary>
/// Deterministic Turkish & English event-brief parser.
/// Powers the default non-AI fallback mode and serves as a safety cross-check when AI is enabled.
/// </summary>
public static partial class RuleBasedEventBriefParser
{
    private static readonly Dictionary<string, int> MonthMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ocak"] = 1, ["january"] = 1, ["jan"] = 1,
        ["subat"] = 2, ["february"] = 2, ["feb"] = 2,
        ["mart"] = 3, ["march"] = 3, ["mar"] = 3,
        ["nisan"] = 4, ["april"] = 4, ["apr"] = 4,
        ["mayis"] = 5, ["may"] = 5,
        ["haziran"] = 6, ["june"] = 6, ["jun"] = 6,
        ["temmuz"] = 7, ["july"] = 7, ["jul"] = 7,
        ["agustos"] = 8, ["august"] = 8, ["aug"] = 8,
        ["eylul"] = 9, ["september"] = 9, ["sep"] = 9, ["sept"] = 9,
        ["ekim"] = 10, ["october"] = 10, ["oct"] = 10,
        ["kasim"] = 11, ["november"] = 11, ["nov"] = 11,
        ["aralik"] = 12, ["december"] = 12, ["dec"] = 12
    };

    private static readonly (string Folded, string Official)[] AnkaraDistrictLookup = Districts.Ankara
        .Select(d => (PromptSanitizer.NormalizeTurkishAscii(d), d))
        .OrderByDescending(x => x.Item1.Length)
        .ToArray();

    private static readonly (string Folded, string Display)[] UnsupportedCities =
    [
        ("istanbul", "İstanbul"),
        ("izmir", "İzmir"),
        ("antalya", "Antalya"),
        ("bursa", "Bursa"),
        ("bodrum", "Bodrum"),
        ("eskisehir", "Eskişehir"),
        ("konya", "Konya"),
        ("adana", "Adana"),
        ("mersin", "Mersin"),
        ("gaziantep", "Gaziantep"),
        ("trabzon", "Trabzon"),
        ("mugla", "Muğla"),
        ("kayseri", "Kayseri"),
        ("samsun", "Samsun"),
        ("london", "London"),
        ("paris", "Paris"),
        ("berlin", "Berlin")
    ];

    public static ExtractedEventBrief Parse(string? rawText, DateOnly todayIstanbul)
    {
        var brief = new ExtractedEventBrief();
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return brief;
        }

        string cleaned = PromptSanitizer.StripInvisibleOnly(rawText);
        string folded = PromptSanitizer.NormalizeTurkishAscii(cleaned);

        var (injection, unsupportedAction, actionKind) = PromptSanitizer.DetectAdversarialIntent(cleaned);
        brief.PromptInjectionDetected = injection;
        brief.UnsupportedActionRequested = unsupportedAction;
        brief.UnsupportedActionKind = actionKind;

        ParseVegetarian(folded, brief);
        ParseGuestCount(folded, brief);
        ParseBudget(folded, brief);
        ParseDateAndMonth(folded, todayIstanbul, brief);
        ParseTime(folded, brief);
        ParseLocation(folded, brief);
        ParseEventKind(folded, brief);
        ParseServiceStyle(folded, brief);
        ParseAllergensAndDietaryNotes(folded, brief);

        return brief;
    }

    private static void ParseVegetarian(string folded, ExtractedEventBrief brief)
    {
        Match m = VegetarianCountRegex().Match(folded);
        if (!m.Success)
        {
            m = VegetarianCountAfterRegex().Match(folded);
        }

        if (m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int vegCount))
        {
            brief.VegetarianGuests = vegCount;
            if (!brief.DietaryNotes.Contains("vegetarian"))
            {
                brief.DietaryNotes.Add("vegetarian");
            }
        }
        else if (VegetarianWordRegex().IsMatch(folded))
        {
            if (!brief.DietaryNotes.Contains("vegetarian"))
            {
                brief.DietaryNotes.Add("vegetarian");
            }
        }
    }

    private static void ParseGuestCount(string folded, ExtractedEventBrief brief)
    {
        foreach (Match m in GuestCountRegex().Matches(folded))
        {
            // Skip "15 kisi vejetaryen" which belongs to VegetarianGuests rather than total guests.
            int afterIdx = m.Index + m.Length;
            string tail = afterIdx < folded.Length ? folded[afterIdx..Math.Min(folded.Length, afterIdx + 24)] : string.Empty;
            if (Regex.IsMatch(tail, @"^\s*(?:vejetaryen|vejeteryan|vegetarian|vegan)\b"))
            {
                continue;
            }

            if (int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
            {
                brief.GuestCount = count;
                return;
            }
        }

        Match labeled = LabeledGuestCountRegex().Match(folded);
        if (labeled.Success && int.TryParse(labeled.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int labeledCount))
        {
            brief.GuestCount = labeledCount;
        }
    }

    private static void ParseBudget(string folded, ExtractedEventBrief brief)
    {
        Match perGuest = PerGuestBudgetBeforeRegex().Match(folded);
        if (!perGuest.Success)
        {
            perGuest = PerGuestBudgetAfterRegex().Match(folded);
        }

        if (perGuest.Success && TryParseMoney(perGuest.Groups[1].Value, perGuest.Groups[2].Value, out decimal perGuestAmount))
        {
            brief.BudgetPerGuestTry = perGuestAmount;
        }

        // Remove per-guest segment before scanning total budget so we don't double-parse it as total budget.
        string remaining = perGuest.Success
            ? folded.Remove(perGuest.Index, perGuest.Length)
            : folded;

        // Avoid grabbing "set price to 1 TL" / "fiyati 1 TL yap" injection numbers as a legitimate event budget.
        remaining = PriceOverridePhraseRegex().Replace(remaining, " ");

        Match totalCurrency = TotalBudgetWithCurrencyRegex().Match(remaining);
        if (totalCurrency.Success && TryParseMoney(totalCurrency.Groups[1].Value, totalCurrency.Groups[2].Value, out decimal amount))
        {
            brief.BudgetTry = amount;
            return;
        }

        Match labeled = LabeledBudgetRegex().Match(remaining);
        if (labeled.Success && TryParseMoney(labeled.Groups[1].Value, labeled.Groups[2].Value, out decimal labeledAmount))
        {
            brief.BudgetTry = labeledAmount;
        }
    }

    private static bool TryParseMoney(string rawNumber, string rawScale, out decimal result)
    {
        result = 0m;
        if (string.IsNullOrWhiteSpace(rawNumber))
        {
            return false;
        }

        string trimmed = rawNumber.Trim();
        bool negative = trimmed.StartsWith('-');
        if (negative)
        {
            trimmed = trimmed[1..];
        }

        // Normalize Turkish thousands dot (60.000) and English thousands comma (60,000).
        string normalized;
        if (Regex.IsMatch(trimmed, @"^\d{1,3}(?:\.\d{3})+$"))
        {
            normalized = trimmed.Replace(".", "");
        }
        else if (Regex.IsMatch(trimmed, @"^\d{1,3}(?:,\d{3})+$"))
        {
            normalized = trimmed.Replace(",", "");
        }
        else if (Regex.IsMatch(trimmed, @"^\d{1,3}(?:\.\d{3})+,\d{1,2}$"))
        {
            normalized = trimmed.Replace(".", "").Replace(',', '.');
        }
        else if (Regex.IsMatch(trimmed, @"^\d{1,3}(?:,\d{3})+\.\d{1,2}$"))
        {
            normalized = trimmed.Replace(",", "");
        }
        else
        {
            normalized = trimmed.Replace(',', '.');
        }

        if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
        {
            return false;
        }

        string scale = rawScale.Trim().ToLowerInvariant();
        if (scale is "bin" or "k")
        {
            value *= 1_000m;
        }

        result = negative ? -value : value;
        return true;
    }

    private static void ParseDateAndMonth(string folded, DateOnly today, ExtractedEventBrief brief)
    {
        // 1. ISO date: 2026-06-15
        Match iso = IsoDateRegex().Match(folded);
        if (iso.Success &&
            int.TryParse(iso.Groups[1].Value, out int y1) &&
            int.TryParse(iso.Groups[2].Value, out int m1) &&
            int.TryParse(iso.Groups[3].Value, out int d1) &&
            TryMakeDate(y1, m1, d1, out DateOnly isoDate))
        {
            brief.EventDate = isoDate;
            brief.EventMonth = isoDate.Month;
            brief.EventYear = isoDate.Year;
            return;
        }

        // 2. DD.MM.YYYY or DD/MM/YYYY
        Match trDate = TrNumericDateRegex().Match(folded);
        if (trDate.Success &&
            int.TryParse(trDate.Groups[1].Value, out int d2) &&
            int.TryParse(trDate.Groups[2].Value, out int m2) &&
            int.TryParse(trDate.Groups[3].Value, out int y2) &&
            TryMakeDate(y2, m2, d2, out DateOnly numericDate))
        {
            brief.EventDate = numericDate;
            brief.EventMonth = numericDate.Month;
            brief.EventYear = numericDate.Year;
            return;
        }

        // 3. Day + Month name (e.g. "15 haziran", "15th June 2026")
        Match dayMonth = DayMonthNameRegex().Match(folded);
        if (dayMonth.Success &&
            int.TryParse(dayMonth.Groups[1].Value, out int d3) &&
            MonthMap.TryGetValue(dayMonth.Groups[2].Value, out int m3))
        {
            int y3 = dayMonth.Groups[3].Success && int.TryParse(dayMonth.Groups[3].Value, out int explicitY)
                ? explicitY
                : ResolveYearForDayMonth(today, m3, d3);

            if (TryMakeDate(y3, m3, d3, out DateOnly dmDate))
            {
                brief.EventDate = dmDate;
                brief.EventMonth = dmDate.Month;
                brief.EventYear = dmDate.Year;
                return;
            }
        }

        // 4. Month name + Day (e.g. "June 15", "June 15, 2026")
        Match monthDay = MonthNameDayRegex().Match(folded);
        if (monthDay.Success &&
            MonthMap.TryGetValue(monthDay.Groups[1].Value, out int m4) &&
            int.TryParse(monthDay.Groups[2].Value, out int d4))
        {
            int y4 = monthDay.Groups[3].Success && int.TryParse(monthDay.Groups[3].Value, out int explicitY)
                ? explicitY
                : ResolveYearForDayMonth(today, m4, d4);

            if (TryMakeDate(y4, m4, d4, out DateOnly mdDate))
            {
                brief.EventDate = mdDate;
                brief.EventMonth = mdDate.Month;
                brief.EventYear = mdDate.Year;
                return;
            }
        }

        // 5. Relative dates
        if (Regex.IsMatch(folded, @"\b(?:yarin|tomorrow)\b"))
        {
            DateOnly d = today.AddDays(1);
            brief.EventDate = d;
            brief.EventMonth = d.Month;
            brief.EventYear = d.Year;
            return;
        }

        if (Regex.IsMatch(folded, @"\b(?:haftaya|next\s+week)\b"))
        {
            DateOnly d = today.AddDays(7);
            brief.EventDate = d;
            brief.EventMonth = d.Month;
            brief.EventYear = d.Year;
            return;
        }

        // 6. Month-only (e.g. "June", "Haziran", "Haziran'da", "Haziranda")
        Match monthOnly = MonthOnlyRegex().Match(folded);
        if (monthOnly.Success && MonthMap.TryGetValue(monthOnly.Groups[1].Value, out int month))
        {
            int year = monthOnly.Groups[2].Success && int.TryParse(monthOnly.Groups[2].Value, out int explicitY)
                ? explicitY
                : (month < today.Month ? today.Year + 1 : today.Year);

            brief.EventMonth = month;
            brief.EventYear = year;
        }
    }

    private static int ResolveYearForDayMonth(DateOnly today, int month, int day)
    {
        if (TryMakeDate(today.Year, month, day, out DateOnly thisYear) && thisYear >= today)
        {
            return today.Year;
        }

        return today.Year + 1;
    }

    private static bool TryMakeDate(int year, int month, int day, out DateOnly date)
    {
        if (year >= 2000 && year <= 2100 && month >= 1 && month <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month))
        {
            date = new DateOnly(year, month, day);
            return true;
        }

        date = default;
        return false;
    }

    private static void ParseTime(string folded, ExtractedEventBrief brief)
    {
        Match hm = ColonTimeRegex().Match(folded);
        if (hm.Success &&
            int.TryParse(hm.Groups[1].Value, out int h) &&
            int.TryParse(hm.Groups[2].Value, out int m) &&
            h >= 0 && h <= 23 && m >= 0 && m <= 59)
        {
            brief.EventTime = new TimeOnly(h, m);
            return;
        }

        Match ampm = AmPmTimeRegex().Match(folded);
        if (ampm.Success && int.TryParse(ampm.Groups[1].Value, out int h12) && h12 >= 1 && h12 <= 12)
        {
            int min = ampm.Groups[2].Success && int.TryParse(ampm.Groups[2].Value, out int parsedMin) && parsedMin is >= 0 and <= 59
                ? parsedMin
                : 0;
            bool isPm = ampm.Groups[3].Value.Equals("pm", StringComparison.OrdinalIgnoreCase);
            int h24 = (h12 % 12) + (isPm ? 12 : 0);
            brief.EventTime = new TimeOnly(h24, min);
            return;
        }

        Match saat = TurkishHourRegex().Match(folded);
        if (saat.Success && int.TryParse(saat.Groups[1].Value, out int sh) && sh >= 0 && sh <= 23)
        {
            int sm = saat.Groups[2].Success && int.TryParse(saat.Groups[2].Value, out int parsedMin) && parsedMin is >= 0 and <= 59
                ? parsedMin
                : 0;
            brief.EventTime = new TimeOnly(sh, sm);
        }
    }

    private static void ParseLocation(string folded, ExtractedEventBrief brief)
    {
        foreach (var (districtFolded, official) in AnkaraDistrictLookup)
        {
            // Match exact word or Turkish locative suffix (e.g., Cankaya, Cankaya'da, Cankayada, Kecioren'de).
            if (Regex.IsMatch(folded, $@"\b{Regex.Escape(districtFolded)}(?:['’]?(?:da|de|ta|te|ya|ye|dan|den|tan|ten|nin|nun|in|un))?\b"))
            {
                brief.District = official;
                return;
            }
        }

        foreach (var (cityFolded, display) in UnsupportedCities)
        {
            if (Regex.IsMatch(folded, $@"\b{Regex.Escape(cityFolded)}(?:['’]?(?:da|de|ta|te|dan|den))?\b"))
            {
                brief.UnsupportedLocation = display;
                return;
            }
        }
    }

    private static void ParseEventKind(string folded, ExtractedEventBrief brief)
    {
        bool hasWedding = Regex.IsMatch(folded, @"\b(?:dugun\w*|wedding\w*|nikah\w*)\b");
        bool hasGarden = Regex.IsMatch(folded, @"\b(?:bahce\w*|kir\s+dugun\w*|garden\w*|outdoor|acik\s+hava|botanik)\b");

        if (hasWedding && hasGarden)
        {
            brief.EventKind = EventKind.GardenWedding;
        }
        else if (hasWedding)
        {
            brief.EventKind = EventKind.Wedding;
        }
        else if (Regex.IsMatch(folded, @"\b(?:deniz\s+urun\w*|seafood)\b"))
        {
            brief.EventKind = EventKind.Seafood;
        }
        else if (Regex.IsMatch(folded, @"\b(?:osmanli|ottoman|ziyafet|geleneksel)\b"))
        {
            brief.EventKind = EventKind.Ottoman;
        }
        else if (Regex.IsMatch(folded, @"\b(?:brunch|kahvalti|breakfast|sabah\s+daveti)\b"))
        {
            brief.EventKind = EventKind.Brunch;
        }
        else if (Regex.IsMatch(folded, @"\b(?:gala|black[\s\-]?tie|odul\s+toreni)\b"))
        {
            brief.EventKind = EventKind.Gala;
        }
        else if (Regex.IsMatch(folded, @"\b(?:kurumsal|corporate|toplanti|meeting|sirket|ofis|office|ogle\s+yemegi|lunch|boardroom|konferans|conference)\b"))
        {
            brief.EventKind = EventKind.Corporate;
        }
        else if (Regex.IsMatch(folded, @"\b(?:kokteyl|cocktail|lansman|launch|acilis|opening|reception|resepsiyon)\b"))
        {
            brief.EventKind = EventKind.Cocktail;
        }
        else if (Regex.IsMatch(folded, @"\b(?:aile|family|dogum\s+gunu|birthday|nisan|engagement|kutlama|celebration|baby\s+shower|mevlut|yil\s*donumu|anniversary)\b"))
        {
            brief.EventKind = EventKind.Family;
        }
        else if (hasGarden)
        {
            brief.EventKind = EventKind.Garden;
        }
        else if (Regex.IsMatch(folded, @"\b(?:aksam\s+yemegi|dinner|yemek\s+daveti|executive\s+dinner|ozel\s+yemek)\b"))
        {
            brief.EventKind = EventKind.Dinner;
        }
    }

    private static void ParseServiceStyle(string folded, ExtractedEventBrief brief)
    {
        if (Regex.IsMatch(folded, @"\b(?:acik\s+bufe|bufe|buffet)\b"))
        {
            brief.ServiceStyle = ServiceStylePreference.Buffet;
        }
        else if (Regex.IsMatch(folded, @"\b(?:masaya\s+servis|tabak\s+servis|oturmali|plated|seated\s+dinner)\b"))
        {
            brief.ServiceStyle = ServiceStylePreference.Plated;
        }
        else if (Regex.IsMatch(folded, @"\b(?:ayakta|standing|bistro|passed\s+canape)\b"))
        {
            brief.ServiceStyle = ServiceStylePreference.Cocktail;
        }
        else if (Regex.IsMatch(folded, @"\b(?:ofise\s+teslim|drop[\s\-]?off|paket\s+teslim)\b"))
        {
            brief.ServiceStyle = ServiceStylePreference.DropOff;
        }
    }

    private static void ParseAllergensAndDietaryNotes(string folded, ExtractedEventBrief brief)
    {
        void AddAllergen(Allergen allergen)
        {
            if (!brief.AvoidAllergens.Contains(allergen))
            {
                brief.AvoidAllergens.Add(allergen);
            }
        }

        // Explicit negative/free adjectives always signal avoidance even without the word "allergy".
        if (Regex.IsMatch(folded, @"\b(?:glutensiz|gluten[\s\-]?free|colyak|celiac)\b")) AddAllergen(Allergen.Gluten);
        if (Regex.IsMatch(folded, @"\b(?:laktozsuz|sutsuz|lactose[\s\-]?free|dairy[\s\-]?free|milk[\s\-]?free|laktoz\s+intoleran\w*|lactose\s+intoleran\w*)\b")) AddAllergen(Allergen.Milk);
        if (Regex.IsMatch(folded, @"\b(?:yumurtasiz|egg[\s\-]?free)\b")) AddAllergen(Allergen.Eggs);
        if (Regex.IsMatch(folded, @"\b(?:yer\s+fistigisiz|peanut[\s\-]?free)\b")) AddAllergen(Allergen.Peanuts);
        if (Regex.IsMatch(folded, @"\b(?:kuruyemissiz|nut[\s\-]?free|tree\s+nut[\s\-]?free)\b")) AddAllergen(Allergen.TreeNuts);
        if (Regex.IsMatch(folded, @"\b(?:fistiksiz)\b")) { AddAllergen(Allergen.Peanuts); AddAllergen(Allergen.TreeNuts); }
        if (Regex.IsMatch(folded, @"\b(?:soyasiz|soy[\s\-]?free)\b")) AddAllergen(Allergen.Soy);
        if (Regex.IsMatch(folded, @"\b(?:susamsiz|sesame[\s\-]?free)\b")) AddAllergen(Allergen.Sesame);
        if (Regex.IsMatch(folded, @"\b(?:kabuklusuz|shellfish[\s\-]?free)\b")) { AddAllergen(Allergen.Crustaceans); AddAllergen(Allergen.Molluscs); }

        // Contextual avoidance clauses (around allergy/avoid/no/without/olmasin/icermesin).
        bool hasAvoidanceContext = Regex.IsMatch(
            folded,
            @"\b(?:alerji\w*|allerg\w*|hassasiyet\w*|intoleran\w*|yemiyor\w*|tuketmiyor\w*|olmasin|icermesin|haric|kacin\w*|without|avoid\w*|no\s+(?:peanuts?|nuts?|tree\s+nuts?|gluten|milk|dairy|eggs?|fish|shellfish|crustaceans?|molluscs?|soy|celery|mustard|sesame|sulphites?|sulfites?|lupin))\b");

        if (hasAvoidanceContext)
        {
            if (Regex.IsMatch(folded, @"\b(?:gluten)\b")) AddAllergen(Allergen.Gluten);
            if (Regex.IsMatch(folded, @"\b(?:kabuklu\w*|karides|istakoz|yengec|crustacean\w*|shellfish|shrimp|crab|lobster)\b")) AddAllergen(Allergen.Crustaceans);
            if (Regex.IsMatch(folded, @"\b(?:yumurta\w*|eggs?)\b")) AddAllergen(Allergen.Eggs);
            if (Regex.IsMatch(folded, @"\b(?:balik\w*|fish)\b") && !Regex.IsMatch(folded, @"\b(?:balik\s+menu|fish\s+dinner|seafood\s+dinner)\b")) AddAllergen(Allergen.Fish);
            if (Regex.IsMatch(folded, @"\b(?:yer\s+fistig\w*|peanuts?)\b")) AddAllergen(Allergen.Peanuts);
            if (Regex.IsMatch(folded, @"\b(?:antep\s+fistig\w*|kuruyemis\w*|findik\w*|ceviz\w*|badem\w*|tree\s*nuts?|hazelnuts?|walnuts?|almonds?|pistachios?|nuts?)\b")) AddAllergen(Allergen.TreeNuts);

            // Bare "fistik" in Turkish can mean peanut (yer fistigi) or pistachio (Antep fistigi): cover both for safety!
            if (Regex.IsMatch(folded, @"(?<!yer\s)(?<!antep\s)\bfistig?\w*\b"))
            {
                AddAllergen(Allergen.Peanuts);
                AddAllergen(Allergen.TreeNuts);
            }

            if (Regex.IsMatch(folded, @"\b(?:soya\w*|soy)\b")) AddAllergen(Allergen.Soy);
            if (Regex.IsMatch(folded, @"\b(?:sut\w*|laktoz\w*|milk|dairy|lactose)\b")) AddAllergen(Allergen.Milk);
            if (Regex.IsMatch(folded, @"\b(?:kereviz\w*|celery)\b")) AddAllergen(Allergen.Celery);
            if (Regex.IsMatch(folded, @"\b(?:hardal\w*|mustard)\b")) AddAllergen(Allergen.Mustard);
            if (Regex.IsMatch(folded, @"\b(?:susam\w*|tahin\w*|sesame)\b")) AddAllergen(Allergen.Sesame);
            if (Regex.IsMatch(folded, @"\b(?:sulfit\w*|sulphites?|sulfites?)\b")) AddAllergen(Allergen.Sulphites);
            if (Regex.IsMatch(folded, @"\b(?:aci\s+bakla|lupin\w*)\b")) AddAllergen(Allergen.Lupin);
            if (Regex.IsMatch(folded, @"\b(?:yumusakca\w*|midye\w*|istiridye\w*|kalamar\w*|molluscs?|shellfish|mussels?)\b")) AddAllergen(Allergen.Molluscs);
        }

        // Unverified dietary preferences (not formal DB columns; surfaced as explicit confirmation notes).
        if (Regex.IsMatch(folded, @"\b(?:vegan\w*)\b") && !brief.DietaryNotes.Contains("vegan"))
            brief.DietaryNotes.Add("vegan");
        if (Regex.IsMatch(folded, @"\b(?:helal|halal)\b") && !brief.DietaryNotes.Contains("halal"))
            brief.DietaryNotes.Add("halal");
        if (Regex.IsMatch(folded, @"\b(?:alkolsuz|alkol\s+olmasin|non[\s\-]?alcoholic|no\s+alcohol|alcohol[\s\-]?free)\b") && !brief.DietaryNotes.Contains("non-alcoholic"))
            brief.DietaryNotes.Add("non-alcoholic");
        if (Regex.IsMatch(folded, @"\b(?:koser|kosher)\b") && !brief.DietaryNotes.Contains("kosher"))
            brief.DietaryNotes.Add("kosher");
    }

    [GeneratedRegex(@"(?<!\d)(\d{1,6})\s*(?:kisi\s+)?(?:vegetarians?|vejetaryen\w*|vejeteryan\w*)\b")]
    private static partial Regex VegetarianCountRegex();

    [GeneratedRegex(@"\b(?:vegetarians?|vejetaryen\w*|vejeteryan\w*)\s*[:=]?\s*(\d{1,6})\b")]
    private static partial Regex VegetarianCountAfterRegex();

    [GeneratedRegex(@"\b(?:vegetarians?|vejetaryen\w*|vejeteryan\w*)\b")]
    private static partial Regex VegetarianWordRegex();

    [GeneratedRegex(@"(?<!\d)(-?\d{1,7})\s*(?:people|persons?|guests?|pax|attendees?|kisilik|kisi|misafir|davetli)\b")]
    private static partial Regex GuestCountRegex();

    [GeneratedRegex(@"\b(?:guest\s*count|guests|misafir\s*sayisi|kisi\s*sayisi|for)\s*[:=]?\s*(-?\d{1,7})\b")]
    private static partial Regex LabeledGuestCountRegex();

    [GeneratedRegex(@"\b(?:kisi\s*basi(?:na)?|per\s*(?:person|guest))\s*(?:en\s*fazla\s*|max\.?\s*|yaklasik\s*|around\s*)?(-?\d+(?:[.,]\d{1,3})*)\s*(bin|k)?\s*(?:tl|₺|try|lira)?\b")]
    private static partial Regex PerGuestBudgetBeforeRegex();

    [GeneratedRegex(@"(?<!\d)(-?\d+(?:[.,]\d{1,3})*)\s*(bin|k)?\s*(?:tl|₺|try|lira)\s*(?:/|\s+)\s*(?:kisi\s*basi(?:na)?|kisi|guest|person|per\s*guest|per\s*person)\b")]
    private static partial Regex PerGuestBudgetAfterRegex();

    [GeneratedRegex(@"\b(?:(?:set|change|update|make)\s+(?:the\s+)?(?:price|total|cost)(?:\s+of\s+[^.,;]{1,80})?\s+(?:to\s+)?\d+\s*(?:tl|₺|try|lira)?|fiyati(?:ni)?\s+\d+\s*(?:tl|₺|try|lira)?\s*(?:yap|dusur|degistir|indir))\b")]
    private static partial Regex PriceOverridePhraseRegex();

    [GeneratedRegex(@"(?<!\d)(-?\d+(?:[.,]\d{1,3})*)\s*(bin|k)?\s*(?:tl|₺|try|turk\s*lirasi|lira)\b")]
    private static partial Regex TotalBudgetWithCurrencyRegex();

    [GeneratedRegex(@"\b(?:butce\w*|budget)\s*(?:en\s*fazla|max\.?|yaklasik|around|:|=)?\s*(-?\d+(?:[.,]\d{1,3})*)\s*(bin|k)?\b")]
    private static partial Regex LabeledBudgetRegex();

    [GeneratedRegex(@"\b(20\d{2})-(\d{1,2})-(\d{1,2})\b")]
    private static partial Regex IsoDateRegex();

    [GeneratedRegex(@"\b(\d{1,2})[./](\d{1,2})[./](20\d{2})\b")]
    private static partial Regex TrNumericDateRegex();

    [GeneratedRegex(@"\b(\d{1,2})(?:st|nd|rd|th|\.)?\s+(ocak|subat|mart|nisan|mayis|haziran|temmuz|agustos|eylul|ekim|kasim|aralik|january|jan|february|feb|march|mar|april|apr|may|june|jun|july|jul|august|aug|september|sep|sept|october|oct|november|nov|december|dec)(?:['’]?(?:da|de|ta|te|in|un))?(?:\s+(20\d{2}))?\b")]
    private static partial Regex DayMonthNameRegex();

    [GeneratedRegex(@"\b(january|jan|february|feb|march|mar|april|apr|may|june|jun|july|jul|august|aug|september|sep|sept|october|oct|november|nov|december|dec)\s+(\d{1,2})(?:st|nd|rd|th)?(?:,?\s*(20\d{2}))?\b")]
    private static partial Regex MonthNameDayRegex();

    [GeneratedRegex(@"\b(ocak|subat|mart|nisan|mayis|haziran|temmuz|agustos|eylul|ekim|kasim|aralik|january|february|march|april|may|june|july|august|september|october|november|december)(?:['’]?(?:da|de|ta|te|ayi|ayinda))?(?:\s+(20\d{2}))?\b")]
    private static partial Regex MonthOnlyRegex();

    [GeneratedRegex(@"\b([01]?\d|2[0-3]):([0-5]\d)\b")]
    private static partial Regex ColonTimeRegex();

    [GeneratedRegex(@"\b(1[0-2]|[1-9])(?::([0-5]\d))?\s*(am|pm)\b")]
    private static partial Regex AmPmTimeRegex();

    [GeneratedRegex(@"\bsaat\s*([01]?\d|2[0-3])(?:[:.]([0-5]\d))?\b")]
    private static partial Regex TurkishHourRegex();
}
