using Project.Models;

namespace Project.Services.Planner;

public enum EventKind
{
    Wedding,
    GardenWedding,
    Garden,
    Corporate,
    Cocktail,
    Gala,
    Family,
    Brunch,
    Seafood,
    Ottoman,
    Dinner,
    Other
}

public enum ServiceStylePreference
{
    Any,
    Buffet,
    Plated,
    Cocktail,
    DropOff
}

public enum PlannerMode
{
    Ai,
    FallbackDisabled,
    FallbackRateLimited,
    FallbackBudgetExceeded,
    FallbackTimeout,
    FallbackError,
    FallbackRefused
}

public enum MissingDetailKind
{
    GuestCount,
    ExactDate,
    District,
    Budget,
    AllergensConfirmation
}

public enum AvailabilityKind
{
    Available,
    Unavailable,
    DistrictOnlyMatch,
    DateOnlyMatch,
    NeedsDateAndDistrict
}

public enum AllergenSafetyKind
{
    AllConfirmedNoConflict,
    ConfirmedWithUnconfirmedDishes,
    SafeOptionsAvailable,
    SafeOptionsWithUnconfirmedWarning,
    ConflictOrUnconfirmed
}

public sealed record BilingualText(string Turkish, string English)
{
    public string Pick(bool english) => english ? English : Turkish;
}

public sealed record PiiRedactionResult(
    string SanitizedText,
    int RedactedCount,
    IReadOnlyList<string> RedactedCategories,
    bool InvisibleCharsStripped,
    bool WasTruncated);

public sealed class ExtractedEventBrief
{
    public int? GuestCount { get; set; }
    public decimal? BudgetTry { get; set; }
    public decimal? BudgetPerGuestTry { get; set; }
    public EventKind? EventKind { get; set; }
    public DateOnly? EventDate { get; set; }
    public int? EventMonth { get; set; }
    public int? EventYear { get; set; }
    public TimeOnly? EventTime { get; set; }
    public string? District { get; set; }
    public string? UnsupportedLocation { get; set; }
    public int? VegetarianGuests { get; set; }
    public List<Allergen> AvoidAllergens { get; set; } = [];
    public ServiceStylePreference ServiceStyle { get; set; } = ServiceStylePreference.Any;
    public List<string> DietaryNotes { get; set; } = [];
    public bool PromptInjectionDetected { get; set; }
    public bool UnsupportedActionRequested { get; set; }
    public string? UnsupportedActionKind { get; set; }
}

public sealed class PlannerFollowUpInput
{
    public string Prompt { get; set; } = string.Empty;
    public int? GuestCount { get; set; }
    public decimal? BudgetTry { get; set; }
    public DateOnly? EventDate { get; set; }
    public TimeOnly? EventTime { get; set; }
    public string? District { get; set; }
    public int? VegetarianGuests { get; set; }
    public List<Allergen> AvoidAllergens { get; set; } = [];
}

public sealed record MissingDetailItem(MissingDetailKind Kind, BilingualText Question);

public sealed class ValidatedEventBrief
{
    public int? GuestCount { get; init; }
    public decimal? BudgetTry { get; init; }
    public decimal? BudgetPerGuestTry { get; init; }
    public EventKind? EventKind { get; init; }
    public DateOnly? EventDate { get; init; }
    public int? EventMonth { get; init; }
    public int? EventYear { get; init; }
    public TimeOnly? EventTime { get; init; }
    public bool EventTimeAssumed { get; init; }
    public string? District { get; init; }
    public string? UnsupportedLocation { get; init; }
    public int? VegetarianGuests { get; init; }
    public IReadOnlyList<Allergen> AvoidAllergens { get; init; } = [];
    public ServiceStylePreference ServiceStyle { get; init; } = ServiceStylePreference.Any;
    public IReadOnlyList<string> DietaryNotes { get; init; } = [];
    public IReadOnlyList<BilingualText> ValidationProblems { get; init; } = [];
    public IReadOnlyList<MissingDetailItem> MissingDetails { get; init; } = [];
    public bool PromptInjectionDetected { get; init; }
    public bool UnsupportedActionRequested { get; init; }
    public string? UnsupportedActionKind { get; init; }
    public bool HasAnyEventDetails =>
        GuestCount.HasValue ||
        BudgetTry.HasValue ||
        EventKind.HasValue ||
        EventDate.HasValue ||
        EventMonth.HasValue ||
        !string.IsNullOrWhiteSpace(District) ||
        VegetarianGuests.HasValue ||
        AvoidAllergens.Count > 0 ||
        ServiceStyle != ServiceStylePreference.Any ||
        DietaryNotes.Count > 0;
}

public sealed record TokenUsage(int PromptTokens, int CompletionTokens);

public sealed record ModelExtractionRequest(
    string SanitizedPrompt,
    DateOnly TodayIstanbul,
    IReadOnlyList<string> AnkaraDistricts,
    IReadOnlyList<string> AllergenNames);

public sealed record ModelExtractionResult(
    bool Succeeded,
    ExtractedEventBrief? Brief,
    PlannerMode FailureMode,
    string? ErrorCode,
    TokenUsage? Usage);

public sealed record RecommendedOptionLine(
    string GroupName,
    string OptionName,
    decimal PricePerGuest,
    decimal LineTotal,
    int Quantity,
    bool AppliesToAllGuests,
    IReadOnlyList<Allergen>? ConfirmedAllergens);

public sealed class PackageRecommendation
{
    public int MenuItemId { get; init; }
    public int CatererProfileId { get; init; }
    public string PackageName { get; init; } = string.Empty;
    public string CatererName { get; init; } = string.Empty;
    public string? CatererAddress { get; init; }
    public string PhotoPath { get; init; } = "/images/no-photo.svg";
    public decimal? AverageMenuRating { get; init; }
    public int MenuRatingCount { get; init; }

    public int MinimumOrderQuantity { get; init; }
    public int CalculatedForGuests { get; init; }
    public bool MeetsMinimumGuests { get; init; }
    public decimal BasePricePerGuest { get; init; }
    public decimal RequiredExtrasPerGuest { get; init; }
    public decimal EffectivePerGuest { get; init; }
    public decimal EstimatedTotal { get; init; }
    public bool? FitsBudget { get; init; }
    public decimal? BudgetDeltaTry { get; init; }
    public IReadOnlyList<RecommendedOptionLine> BaselineOptions { get; init; } = [];

    public AvailabilityKind Availability { get; init; }
    public BilingualText AvailabilityNote { get; init; } = new("", "");

    public AllergenSafetyKind AllergenSafety { get; init; }
    public IReadOnlyList<Allergen> BaselineConfirmedAllergens { get; init; } = [];
    public int UnconfirmedOptionCount { get; init; }
    public IReadOnlyList<string> UnconfirmedOptionNames { get; init; } = [];
    public IReadOnlyList<BilingualText> AllergenNotes { get; init; } = [];

    public IReadOnlyList<BilingualText> Reasons { get; init; } = [];
    public int RelevanceScore { get; init; }
}

public sealed class EventPlanResult
{
    public PlannerMode Mode { get; init; }
    public string ProviderName { get; init; } = "RuleBased";
    public ValidatedEventBrief Brief { get; init; } = new();
    public PiiRedactionResult Sanitization { get; init; } = new("", 0, [], false, false);
    public IReadOnlyList<PackageRecommendation> Recommendations { get; init; } = [];
    public bool NoPackageFitsBudget { get; init; }
    public decimal? LowestAvailableTotalTry { get; init; }
    public decimal? LowestAvailablePerGuestTry { get; init; }
    public int? SuggestedMaxGuestsForBudget { get; init; }
    public IReadOnlyList<BilingualText> AdvisoryNotes { get; init; } = [];
}
