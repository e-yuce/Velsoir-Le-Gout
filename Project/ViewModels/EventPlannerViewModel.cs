using Project.Models;
using Project.Services.Planner;

namespace Project.ViewModels;

public sealed class EventPlannerViewModel
{
    public string Prompt { get; set; } = string.Empty;

    public int? GuestCount { get; set; }
    public decimal? BudgetTry { get; set; }
    public DateOnly? EventDate { get; set; }
    public TimeOnly? EventTime { get; set; }
    public string? District { get; set; }
    public int? VegetarianGuests { get; set; }
    public List<Allergen> AvoidAllergens { get; set; } = [];

    public bool HasSubmitted { get; set; }
    public bool EmptySubmission { get; set; }
    public bool IsAiConfigured { get; set; }
    public int MaxPromptCharacters { get; set; } = 1000;
    public int? RateLimitRetryAfterSeconds { get; set; }

    public EventPlanResult? Result { get; set; }

    public bool HasAnyFollowUpFields =>
        GuestCount.HasValue ||
        BudgetTry.HasValue ||
        EventDate.HasValue ||
        EventTime.HasValue ||
        !string.IsNullOrWhiteSpace(District) ||
        VegetarianGuests.HasValue ||
        AvoidAllergens.Count > 0;
}
