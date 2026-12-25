namespace Project.Services.Planner;

/// <summary>
/// Swappable model boundary. The model ONLY converts sanitized free text into a structured brief;
/// it never accesses the database, pricing, bookings, payments, or write operations.
/// </summary>
public interface IEventBriefModel
{
    string ProviderName { get; }
    Task<ModelExtractionResult> ExtractAsync(ModelExtractionRequest request, CancellationToken cancellationToken);
}
