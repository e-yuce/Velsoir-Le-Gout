using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Project.Controllers;
using Project.Data;
using Project.Models;
using Project.Services;
using Project.Services.Planner;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<VelsoirLeGoutContext>(options =>
{
    string? connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "DefaultConnection is missing. Set it with User Secrets or the ConnectionStrings__DefaultConnection environment variable."
        );
    }

    options.UseSqlServer(connectionString);
});

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.Configure<GoogleMapsSettings>(
    builder.Configuration.GetSection("GoogleMaps"));

builder.Services.Configure<EventPlannerOptions>(
    builder.Configuration.GetSection(EventPlannerOptions.SectionName));

builder.Services.AddMemoryCache();

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<UiLanguage>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<OrderSteps>();
builder.Services.AddScoped<OrderEmails>();
builder.Services.AddHttpClient(nameof(DemoPay));
builder.Services.AddSingleton<DemoPay>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddHostedService<PaymentUpkeep>();
builder.Services.AddScoped<ILogService, LogService>();
builder.Services.AddSingleton<ILoginAttemptService, LoginAttemptService>();
builder.Services.AddScoped<AccountLinks>();
builder.Services.AddSingleton<AccountEmails>();
builder.Services.AddHostedService(services => services.GetRequiredService<AccountEmails>());

builder.Services.AddScoped<IReceiptPdfService, ReceiptPdfService>();
builder.Services.AddScoped<IAgreementPdfService, AgreementPdfService>();

builder.Services.AddScoped<ILiveCallService, LiveCallService>();

builder.Services.AddHttpClient<IGoogleMapsService, GoogleMapsService>();
builder.Services.AddHttpClient(OpenAiCompatibleEventBriefModel.HttpClientName);
builder.Services.AddSingleton<IPlannerRateLimiter, PlannerRateLimiter>();
builder.Services.AddSingleton<IPlannerBudgetTracker, PlannerBudgetTracker>();
builder.Services.AddScoped<IEventBriefModel, OpenAiCompatibleEventBriefModel>();
builder.Services.AddScoped<EventRecommendationEngine>();
builder.Services.AddScoped<EventPlannerService>();

var cookieSecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "Velsoir.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = cookieSecurePolicy;

        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // A deactivated account or an old password must not keep working until the cookie expires.
        options.Events.OnValidatePrincipal = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<VelsoirLeGoutContext>();

            if (!int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out int userId) ||
                !Guid.TryParse(context.Principal.FindFirstValue(AccountController.StampClaim), out Guid stamp) ||
                !await db.Users.AnyAsync(u => u.UserId == userId && u.SecurityStamp == stamp && u.IsActive))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "Velsoir.AntiForgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(15);
    options.Cookie.Name = "Velsoir.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});

builder.Services.AddHealthChecks().AddDbContextCheck<VelsoirLeGoutContext>();

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

// One line per page request. Query strings, headers and bodies stay out because they can hold personal data.
builder.Services.AddHttpLogging(options =>
{
    options.CombineLogs = true;
    options.LoggingFields =
        HttpLoggingFields.RequestMethod |
        HttpLoggingFields.RequestPath |
        HttpLoggingFields.ResponseStatusCode |
        HttpLoggingFields.Duration;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(app.Configuration["SiteUrl"]))
{
    throw new InvalidOperationException(
        "SiteUrl is missing. Set it to the public address of the site, such as https://example.com. Links in emails start with it.");
}

// Creates the database with sample accounts whose passwords are public. For local use only.
if (app.Configuration.GetValue<bool>("DemoDatabase"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();

    await db.Database.MigrateAsync();
    await SampleData.AddAsync(db);
}

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Browsers post numbers with a decimal point, so never parse them with the server's own culture.
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    SupportedCultures = [CultureInfo.InvariantCulture],
    SupportedUICultures = [CultureInfo.InvariantCulture],
    RequestCultureProviders = []
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        string csp =
            "default-src 'self'; " +
            "base-uri 'self'; " +
            "object-src 'none'; " +
            "frame-ancestors 'none'; " +
            "form-action 'self'; " +

            "img-src 'self' data: blob: " +
            "https://maps.gstatic.com " +
            "https://*.gstatic.com " +
            "https://maps.googleapis.com " +
            "https://*.googleapis.com " +
            "https://*.ggpht.com " +
            "https://*.googleusercontent.com " +
            "https://meet.jit.si " +
            "https://*.jit.si " +
            "https://*.jitsi.net " +
            "https://*.8x8.vc; " +

            "script-src 'self' 'unsafe-inline' " +
            "https://maps.googleapis.com " +
            "https://maps.gstatic.com " +
            "https://meet.jit.si " +
            "https://*.jit.si " +
            "https://*.jitsi.net " +
            "https://*.8x8.vc; " +

            "style-src 'self' 'unsafe-inline' " +
            "https://fonts.googleapis.com " +
            "https://meet.jit.si " +
            "https://*.jit.si; " +

            "font-src 'self' data: " +
            "https://fonts.gstatic.com " +
            "https://meet.jit.si " +
            "https://*.jit.si; " +

            "connect-src 'self' " +
            "https://maps.googleapis.com " +
            "https://maps.gstatic.com " +
            "https://*.googleapis.com " +
            "https://meet.jit.si " +
            "https://*.jit.si " +
            "wss://meet.jit.si " +
            "wss://*.jit.si " +
            "https://*.jitsi.net " +
            "wss://*.jitsi.net " +
            "https://*.8x8.vc " +
            "wss://*.8x8.vc; " +

            "frame-src 'self' " +
            "https://meet.jit.si " +
            "https://*.jit.si " +
            "https://*.jitsi.net " +
            "https://*.8x8.vc; " +

            "media-src 'self' blob: data: " +
            "https://meet.jit.si " +
            "https://*.jit.si " +
            "https://*.jitsi.net " +
            "https://*.8x8.vc; " +

            "worker-src 'self' blob:; " +
            "child-src 'self' blob: " +
            "https://meet.jit.si " +
            "https://*.jit.si " +
            "https://*.jitsi.net " +
            "https://*.8x8.vc;";

        if (context.Request.IsHttps)
        {
            csp += " upgrade-insecure-requests;";
        }

        context.Response.Headers["Content-Security-Policy"] = csp;
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

        context.Response.Headers["Permissions-Policy"] =
            "geolocation=(self), " +
            "camera=(self \"https://meet.jit.si\" \"https://*.jit.si\"), " +
            "microphone=(self \"https://meet.jit.si\" \"https://*.jit.si\"), " +
            "fullscreen=(self \"https://meet.jit.si\" \"https://*.jit.si\"), " +
            "display-capture=(self \"https://meet.jit.si\" \"https://*.jit.si\")";

        context.Response.Headers["X-Permitted-Cross-Domain-Policies"] = "none";

        string requestPath = context.Request.Path.Value ?? string.Empty;
        bool isStaticFile = System.IO.Path.HasExtension(requestPath);

        if (!isStaticFile)
        {
            context.Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            context.Response.Headers["Pragma"] = "no-cache";
            context.Response.Headers["Expires"] = "0";
        }

        return Task.CompletedTask;
    });

    await next();
});

// The demo payment company runs in this same app and reports over plain HTTP, so it needs no trusted certificate.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/PaymentNotices"),
    branch => branch.UseHttpsRedirection());

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        string path = context.Context.Request.Path.Value ?? string.Empty;

        bool isUploadedFile =
            path.StartsWith("/uploads", StringComparison.OrdinalIgnoreCase);

        bool isRobotOrSitemap =
            path.EndsWith("robots.txt", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith("sitemap.xml", StringComparison.OrdinalIgnoreCase);

        if (isUploadedFile || isRobotOrSitemap)
        {
            context.Context.Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            context.Context.Response.Headers["Pragma"] = "no-cache";
            context.Context.Response.Headers["Expires"] = "0";
        }
        else
        {
            context.Context.Response.Headers["Cache-Control"] = "public,max-age=31536000,immutable";
        }
    }
});

app.UseRouting();
app.UseHttpLogging();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").ShortCircuit();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
