using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Project.Services;
using Project.Services.Planner;
using Project.ViewModels;

namespace Project.Controllers;

/// <summary>
/// Read-only event planning assistant.
/// Never writes to orders, payments, caterer approvals, or SystemLogs with user prompt text.
/// </summary>
[AllowAnonymous]
public class PlannerController(
    EventPlannerService planner,
    IPlannerRateLimiter rateLimiter,
    IOptions<EventPlannerOptions> options) : Controller
{
    private readonly EventPlannerService _planner = planner;
    private readonly IPlannerRateLimiter _rateLimiter = rateLimiter;
    private readonly EventPlannerOptions _options = options.Value;

    [HttpGet]
    public IActionResult Index()
    {
        return View(new EventPlannerViewModel
        {
            IsAiConfigured = _planner.IsAiConfigured,
            MaxPromptCharacters = _options.MaxPromptCharacters
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(EventPlannerViewModel model, CancellationToken cancellationToken)
    {
        model ??= new EventPlannerViewModel();
        model.AvoidAllergens ??= [];
        model.Prompt ??= string.Empty;
        model.IsAiConfigured = _planner.IsAiConfigured;
        model.MaxPromptCharacters = _options.MaxPromptCharacters;
        model.HasSubmitted = true;

        string visitorKey = GetVisitorKey();
        if (!_rateLimiter.TryAcquirePageRequest(visitorKey, _options.MaxPageRequestsPerHourPerVisitor, out TimeSpan retryAfter))
        {
            int seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
            model.RateLimitRetryAfterSeconds = seconds;
            return View(model);
        }

        if (string.IsNullOrWhiteSpace(model.Prompt) && !model.HasAnyFollowUpFields)
        {
            model.EmptySubmission = true;
            return View(model);
        }

        var input = new PlannerFollowUpInput
        {
            Prompt = model.Prompt,
            GuestCount = model.GuestCount,
            BudgetTry = model.BudgetTry,
            EventDate = model.EventDate,
            EventTime = model.EventTime,
            District = model.District,
            VegetarianGuests = model.VegetarianGuests,
            AvoidAllergens = model.AvoidAllergens.Distinct().ToList()
        };

        model.Result = await _planner.PlanAsync(input, visitorKey, cancellationToken);
        return View(model);
    }

    private string GetVisitorKey()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            return $"user:{userId}";
        }

        string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return string.IsNullOrWhiteSpace(ip) ? "ip:unknown" : $"ip:{ip}";
    }
}
