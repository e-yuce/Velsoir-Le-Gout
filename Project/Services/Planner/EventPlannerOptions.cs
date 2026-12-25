namespace Project.Services.Planner;

/// <summary>
/// Configuration for the optional AI event planner.
/// AI stays off until both EnableAi is true and the runner supplies an API key.
/// </summary>
public sealed class EventPlannerOptions
{
    public const string SectionName = "EventPlanner";

    public bool EnableAi { get; set; } = false;
    public string Provider { get; set; } = "OpenAiCompatible";

    /// <summary>
    /// OpenAI-compatible Chat Completions endpoint.
    /// Defaults to OpenAI's endpoint; works with any OpenAI-compatible provider (e.g. Gemini OpenAI compatibility or local Ollama).
    /// </summary>
    public string Endpoint { get; set; } = "https://api.openai.com/v1/chat/completions";

    /// <summary>
    /// Model identifier. Default pricing constants match gpt-6-luna ($0.10/1M input, $0.50/1M output).
    /// </summary>
    public string Model { get; set; } = "gpt-6-luna";

    /// <summary>Keep empty in appsettings.json; supply via User Secrets or environment variables.</summary>
    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 10;
    public int MaxRequestsPerHourPerVisitor { get; set; } = 20;
    public int MaxPageRequestsPerHourPerVisitor { get; set; } = 120;
    public decimal MonthlyBudgetUsd { get; set; } = 5.00m;
    public decimal InputCostPerMillionTokensUsd { get; set; } = 0.10m;
    public decimal OutputCostPerMillionTokensUsd { get; set; } = 0.50m;
    public int MaxOutputTokens { get; set; } = 450;
    public int MaxPromptCharacters { get; set; } = 1000;

    public bool HasValidEndpoint =>
        Uri.TryCreate(Endpoint, UriKind.Absolute, out Uri? uri) &&
        (uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
         (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) && uri.IsLoopback));

    public bool IsAiConfigured =>
        EnableAi &&
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.IsNullOrWhiteSpace(Model) &&
        HasValidEndpoint;

    public decimal EstimateWorstCaseCallCostUsd(int sanitizedPromptCharacters)
    {
        // Conservative token estimate (~1 token per 2 chars for Turkish/Unicode + 650 tokens for developer prompt & schema).
        int estimatedInputTokens = Math.Max(650, (sanitizedPromptCharacters / 2) + 650);
        int estimatedOutputTokens = Math.Clamp(MaxOutputTokens, 100, 4096);
        return ComputeCostUsd(estimatedInputTokens, estimatedOutputTokens);
    }

    public decimal ComputeCostUsd(int promptTokens, int completionTokens)
    {
        decimal input = Math.Max(0, promptTokens) * Math.Max(0m, InputCostPerMillionTokensUsd) / 1_000_000m;
        decimal output = Math.Max(0, completionTokens) * Math.Max(0m, OutputCostPerMillionTokensUsd) / 1_000_000m;
        return input + output;
    }
}
