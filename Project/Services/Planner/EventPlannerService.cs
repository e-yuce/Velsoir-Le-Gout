using Microsoft.Extensions.Options;
using Project.Models;

namespace Project.Services.Planner;

/// <summary>
/// Orchestrates the feature-flagged AI event planner:
/// sanitize & redact PII -> check feature flag, rate limit, and monthly budget ->
/// call swappable model OR deterministic fallback -> validate & merge -> read-only SQL recommendations.
/// Never logs raw user prompts or PII, and has zero write access to orders/payments/approvals.
/// </summary>
public sealed class EventPlannerService(
    IOptions<EventPlannerOptions> options,
    IEventBriefModel model,
    IPlannerRateLimiter rateLimiter,
    IPlannerBudgetTracker budgetTracker,
    EventRecommendationEngine recommendations,
    TimeProvider clock)
{
    private readonly EventPlannerOptions _options = options.Value;
    private readonly IEventBriefModel _model = model;
    private readonly IPlannerRateLimiter _rateLimiter = rateLimiter;
    private readonly IPlannerBudgetTracker _budgetTracker = budgetTracker;
    private readonly EventRecommendationEngine _recommendations = recommendations;
    private readonly TimeProvider _clock = clock;

    public bool IsAiConfigured => _options.IsAiConfigured;

    public async Task<EventPlanResult> PlanAsync(
        PlannerFollowUpInput input,
        string visitorKey,
        CancellationToken cancellationToken = default)
    {
        DateOnly todayIstanbul = Istanbul.Today(_clock);

        PiiRedactionResult sanitization = PromptSanitizer.SanitizeForModel(
            input.Prompt,
            _options.MaxPromptCharacters);

        // Always compute deterministic parse for fallback AND safety cross-checking.
        ExtractedEventBrief deterministicBrief = RuleBasedEventBriefParser.Parse(
            sanitization.SanitizedText,
            todayIstanbul);

        ExtractedEventBrief primaryBrief = deterministicBrief;
        PlannerMode mode = PlannerMode.FallbackDisabled;
        string providerName = "RuleBased";

        if (_options.IsAiConfigured && !string.IsNullOrWhiteSpace(sanitization.SanitizedText))
        {
            if (!_rateLimiter.TryAcquireAiCall(visitorKey, _options.MaxRequestsPerHourPerVisitor, out _))
            {
                mode = PlannerMode.FallbackRateLimited;
            }
            else
            {
                decimal worstCaseCost = _options.EstimateWorstCaseCallCostUsd(sanitization.SanitizedText.Length);
                if (!_budgetTracker.TryReserve(worstCaseCost, _options.MonthlyBudgetUsd, out BudgetReservation reservation))
                {
                    mode = PlannerMode.FallbackBudgetExceeded;
                }
                else
                {
                    bool settled = false;
                    try
                    {
                        var request = new ModelExtractionRequest(
                            sanitization.SanitizedText,
                            todayIstanbul,
                            Districts.Ankara,
                            Enum.GetNames<Allergen>());

                        ModelExtractionResult extraction = await _model.ExtractAsync(request, cancellationToken);

                        if (extraction.Succeeded && extraction.Brief != null)
                        {
                            decimal actualCost = extraction.Usage != null
                                ? _options.ComputeCostUsd(extraction.Usage.PromptTokens, extraction.Usage.CompletionTokens)
                                : worstCaseCost;

                            _budgetTracker.Complete(reservation, actualCost);
                            settled = true;

                            primaryBrief = extraction.Brief;
                            mode = PlannerMode.Ai;
                            providerName = _model.ProviderName;
                        }
                        else
                        {
                            if (extraction.Usage != null)
                            {
                                decimal actualCost = _options.ComputeCostUsd(
                                    extraction.Usage.PromptTokens,
                                    extraction.Usage.CompletionTokens);
                                _budgetTracker.Complete(reservation, actualCost);
                            }
                            else if (extraction.FailureMode == PlannerMode.FallbackTimeout)
                            {
                                // Timeout after sending may still have billed input tokens; account conservatively.
                                _budgetTracker.Complete(reservation, worstCaseCost);
                            }
                            else
                            {
                                _budgetTracker.Release(reservation);
                            }

                            settled = true;
                            mode = extraction.FailureMode;
                        }
                    }
                    finally
                    {
                        if (!settled)
                        {
                            _budgetTracker.Release(reservation);
                        }
                    }
                }
            }
        }

        ValidatedEventBrief validated = EventBriefValidator.ValidateAndMerge(
            primaryBrief,
            ReferenceEquals(primaryBrief, deterministicBrief) ? null : deterministicBrief,
            input,
            todayIstanbul);

        var (recs, noBudgetFit, lowestTotal, lowestPerGuest, suggestedMaxGuests, advisoryNotes) =
            await _recommendations.RecommendAsync(validated, cancellationToken);

        return new EventPlanResult
        {
            Mode = mode,
            ProviderName = providerName,
            Brief = validated,
            Sanitization = sanitization,
            Recommendations = recs,
            NoPackageFitsBudget = noBudgetFit,
            LowestAvailableTotalTry = lowestTotal,
            LowestAvailablePerGuestTry = lowestPerGuest,
            SuggestedMaxGuestsForBudget = suggestedMaxGuests,
            AdvisoryNotes = advisoryNotes
        };
    }
}
