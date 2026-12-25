using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Project.Models;
using static Microsoft.Playwright.Assertions;

namespace Velsoir.Tests;

/// <summary>The main journeys in a real Chrome, against the app on a real port.</summary>
public class BrowserTests : AppTest
{
    private IPlaywright _playwright = null!;
    private IBrowser _chrome = null!;

    protected override bool RealPort => true;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _playwright = await Playwright.CreateAsync();
        _chrome = await _playwright.Chromium.LaunchAsync(new() { Channel = "chrome" });
    }

    public override async ValueTask DisposeAsync()
    {
        if (_chrome != null)
        {
            await _chrome.CloseAsync();
        }

        _playwright?.Dispose();
        await base.DisposeAsync();
    }

    [Fact]
    public async Task A_booking_goes_from_the_package_page_to_a_review()
    {
        var customer = await SignInAsync(World.Customer);
        await BookAsync(customer);

        var caterer = await SignInAsync(World.CatererA.User);
        await caterer.GotoAsync("/CatererOrders");
        await ClickAsync(caterer, "Accept order");
        await ExpectStatusAsync(caterer, "Confirmed");
        await ClickAsync(caterer, "Start preparing");
        await ExpectStatusAsync(caterer, "Preparing");

        // Nothing can be delivered or reviewed before the event.
        await Expect(Button(caterer, "Mark as delivered")).ToHaveCountAsync(0);
        await customer.GotoAsync("/Orders/MyOrders");
        await Expect(customer.GetByText("Available after completion")).ToBeVisibleAsync();

        App.Clock.Offset = TimeSpan.FromDays(31);
        caterer = await SignInAsync(World.CatererA.User);
        await caterer.GotoAsync("/CatererOrders");
        await ClickAsync(caterer, "Mark as delivered");
        await ExpectStatusAsync(caterer, "Delivered");

        customer = await SignInAsync(World.Customer);
        await customer.GotoAsync("/Orders/MyOrders");
        await ClickAsync(customer, "Everything arrived");
        await ExpectStatusAsync(customer, "Completed");

        await customer.GetByRole(AriaRole.Link, new() { Name = "Rate", Exact = true }).ClickAsync();
        await CheckScreenAsync(customer, "rating");
        await customer.GetByLabel("Menu Item Rating").SelectOptionAsync("5");
        await customer.GetByLabel("Caterer Rating").SelectOptionAsync("4");
        await customer.GetByLabel("Comment").FillAsync("Everyone asked for the fish recipe.");
        await ClickAsync(customer, "Submit Rating");
        await Expect(customer.GetByText("Rated", new() { Exact = true })).ToBeVisibleAsync();

        await customer.GotoAsync($"/Menu/Details/{World.Alpha.MenuItemId}");
        await Expect(customer.GetByText("Everyone asked for the fish recipe.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_caterer_declines_with_a_reason_the_customer_can_read()
    {
        var customer = await SignInAsync(World.Customer);
        await BookAsync(customer);

        var caterer = await SignInAsync(World.CatererA.User);
        await caterer.GotoAsync("/CatererOrders");
        await caterer.GetByText("Decline order", new() { Exact = true }).ClickAsync();

        // The browser itself asks for the missing reason.
        await ClickAsync(caterer, "Confirm: decline order");
        await ExpectStatusAsync(caterer, "Waiting for the caterer");

        await caterer.GetByLabel("Reason").FillAsync("Our kitchen is closed for repairs.");
        await ClickAsync(caterer, "Confirm: decline order");
        await ExpectStatusAsync(caterer, "Declined");

        await customer.GotoAsync("/Orders/MyOrders");
        await ExpectStatusAsync(customer, "Declined");
        await customer.GetByText("History", new() { Exact = true }).ClickAsync();
        await Expect(customer.GetByText("Our kitchen is closed for repairs.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_customer_cancels_a_confirmed_order()
    {
        var customer = await SignInAsync(World.Customer);
        await BookAsync(customer);

        var caterer = await SignInAsync(World.CatererA.User);
        await caterer.GotoAsync("/CatererOrders");
        await ClickAsync(caterer, "Accept order");
        await ExpectStatusAsync(caterer, "Confirmed");

        await customer.GotoAsync("/Orders/MyOrders");
        await customer.GetByText("Cancel order", new() { Exact = true }).ClickAsync();
        await ClickAsync(customer, "Confirm: cancel order");
        await ExpectStatusAsync(customer, "Cancelled");

        await caterer.ReloadAsync();
        await ExpectStatusAsync(caterer, "Cancelled");
        Assert.Equal(PaymentStatus.Refunded, await App.DbAsync(db => db.Orders.Select(o => o.PaymentStatus).SingleAsync()));
    }

    [Fact]
    public async Task A_failed_payment_can_be_tried_again()
    {
        var customer = await SignInAsync(World.Customer);

        await BookAsync(customer, async page =>
        {
            await ClickAsync(page, "Let the payment fail");
            await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Payment failed" })).ToBeVisibleAsync();
            await page.GetByRole(AriaRole.Link, new() { Name = "Try again" }).ClickAsync();

            // The page then has to notice by itself that the payment arrived.
            await ClickAsync(page, "Pay, and tell the site 15 seconds late");
        });
    }

    [Fact]
    public async Task A_forgotten_password_can_be_replaced()
    {
        const string newPassword = "Another-Passw0rd!";

        var page = await OpenAsync();
        await page.GotoAsync("/Account/Login");
        await page.GetByRole(AriaRole.Link, new() { Name = "Forgot your password?" }).ClickAsync();
        await page.GetByLabel("Email").FillAsync(World.Customer.Email);
        await ClickAsync(page, "Send the link");
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("If an account");

        string body = (await App.Email.WaitForAsync(World.Customer.Email)).Body;
        await page.GotoAsync(new Uri(Regex.Match(body, @"https://\S+").Value).PathAndQuery);
        await CheckScreenAsync(page, "reset-form");
        await page.GetByLabel("New password", new() { Exact = true }).FillAsync(newPassword);
        await page.GetByLabel("Repeat the new password").FillAsync(newPassword);
        await ClickAsync(page, "Save");
        await Expect(page.GetByText("Your password is changed.")).ToBeVisibleAsync();

        await SignInAsync(World.Customer, newPassword);
    }

    [Fact]
    public async Task A_dispute_can_be_closed_with_a_partial_refund_on_a_phone()
    {
        var customer = await SignInAsync(World.Customer);
        await BookAsync(customer);
        var caterer = await SignInAsync(World.CatererA.User);
        await caterer.GotoAsync("/CatererOrders");
        await ClickAsync(caterer, "Accept order");
        await ExpectStatusAsync(caterer, "Confirmed");
        App.Clock.Offset = TimeSpan.FromDays(31);
        customer = await SignInAsync(World.Customer);
        await customer.GotoAsync("/Orders/MyOrders");
        await customer.GetByText("Report a problem", new() { Exact = true }).ClickAsync();
        await customer.Locator("details[open] [name=reason]").FillAsync("One dish missing");
        await ClickAsync(customer, "Confirm: report a problem");
        await ExpectStatusAsync(customer, "Problem reported");

        var admin = await SignInAsync(World.Admin);
        await admin.SetViewportSizeAsync(375, 812);
        await admin.GotoAsync("/Admin/Orders");
        await admin.GetByText("Close order", new() { Exact = true }).ClickAsync();
        await admin.Locator("details[open] [name=reason]").FillAsync("One dish missing");
        await admin.GetByLabel("Give back part").FillAsync("360.50");
        await FitsAsync(admin);
        await ClickAsync(admin, "Confirm: close order");
        await Expect(admin.Locator(".mg-order")).ToHaveCountAsync(0);
        await customer.ReloadAsync();
        await Expect(customer.Locator(".ord-payment")).ToContainTextAsync("360.50 TL given back");
    }

    [Fact]
    public async Task Mobile_navigation_supports_the_keyboard_and_stays_available_without_scripts()
    {
        var page = await OpenAsync(english: false);
        await page.SetViewportSizeAsync(375, 812);
        await page.GotoAsync("/");
        await page.Keyboard.PressAsync("Tab");
        await Expect(page.Locator(".skip-link")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        await page.Keyboard.PressAsync("Tab");
        await Expect(page.Locator("main a").First).ToBeFocusedAsync();

        var toggle = page.Locator(".nav-toggle");
        await toggle.PressAsync("Enter");
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Keyboard.PressAsync("Tab");
        await Expect(page.Locator("#navigation a").First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(toggle).ToBeFocusedAsync();
        await Expect(page.Locator("#navigation")).ToBeHiddenAsync();

        var plain = await _chrome.NewPageAsync(new() { JavaScriptEnabled = false, IgnoreHTTPSErrors = true });
        await plain.SetViewportSizeAsync(375, 812);
        await plain.GotoAsync(App.Address + "/");
        await Expect(plain.Locator("#navigation a").First).ToBeVisibleAsync();
        await FitsAsync(plain);
    }

    [Fact]
    public async Task Selected_menu_survives_two_step_login()
    {
        await using var app = new App(twoFactor: true, realPort: true);
        await app.CreateDatabaseAsync();
        var context = await _chrome.NewContextAsync(new() { BaseURL = app.Address, IgnoreHTTPSErrors = true });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await page.Locator($"a[href*='Login?menu={app.World.Alpha.MenuItemId}']").ClickAsync();
        await page.Locator("#Email").FillAsync(app.World.Customer.Email);
        await page.Locator("#Password").FillAsync(World.Password);
        await ClickAsync(page, "Devam et");
        await Expect(page.Locator("#Code")).ToBeVisibleAsync();
        await CheckScreenAsync(page, "verify");
        var email = await app.Email.WaitForAsync(app.World.Customer.Email);
        await page.Locator("#Code").FillAsync(Regex.Match(email.Body, @"\b\d{6}\b").Value);
        await ClickAsync(page, "Doğrula");
        await Expect(page).ToHaveURLAsync($"{app.Address}/Menu/Details/{app.World.Alpha.MenuItemId}");
    }

    private static async Task CheckScreenAsync(IPage page, string name)
    {
        var output = Environment.GetEnvironmentVariable("VELSOIR_SCREENSHOTS");
        var axePath = Environment.GetEnvironmentVariable("VELSOIR_AXE_JS");
        string? axeScript = !string.IsNullOrWhiteSpace(axePath) && File.Exists(axePath)
            ? await File.ReadAllTextAsync(axePath)
            : null;

        foreach (var width in new[] { 375, 768, 1440 })
        {
            await page.SetViewportSizeAsync(width, width == 375 ? 812 : width == 768 ? 1024 : 900);
            await FitsAsync(page);

            int brokenImages = await page.EvaluateAsync<int>(
                "async () => { await Promise.all([...document.images].map(i => { i.loading = 'eager'; return i.decode().catch(() => {}); })); return [...document.images].filter(i => !i.naturalWidth).length; }");
            Assert.Equal(0, brokenImages);

            if (axeScript != null)
            {
                bool hasAxe = await page.EvaluateAsync<bool>("() => Boolean(window.axe)");
                if (!hasAxe)
                {
                    await page.AddScriptTagAsync(new() { Content = axeScript });
                }

                string[] violations = await page.EvaluateAsync<string[]>(
                    @"async () => {
                        const res = await axe.run({
                            runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
                            resultTypes: ['violations']
                        });
                        return res.violations.map(v => `${v.id} (${v.nodes.length}): ${v.nodes[0]?.target?.join(' ')} - ${v.nodes[0]?.failureSummary}`);
                    }");

                Assert.True(violations.Length == 0, $"{name} @ {width}px had axe violations:\n{string.Join('\n', violations)}");
            }

            if (!string.IsNullOrWhiteSpace(output))
            {
                Directory.CreateDirectory(output);
                await page.ScreenshotAsync(new() { Path = Path.Combine(output, $"{name}-{width}.png"), FullPage = true });
            }
        }
    }

    [Theory]
    [InlineData(375)]
    [InlineData(768)]
    [InlineData(1440)]
    public async Task Home_and_search_fit_and_switch_language(int width)
    {
        var page = await OpenAsync(english: false);
        await page.SetViewportSizeAsync(width, 900);
        await page.GotoAsync("/");
        await Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "tr");
        await Expect(page.Locator("h1")).ToBeVisibleAsync();
        await FitsAsync(page);
        await ClickAsync(page, "EN · English");
        await Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "en");
        await page.GotoAsync("/Account/Login");
        await page.GetByLabel("Email").FillAsync(World.Customer.Email);
        await page.GetByLabel("Password").FillAsync(World.Password);
        await ClickAsync(page, "Continue");
        await Expect(page).Not.ToHaveURLAsync(new Regex("/Account/Login"));
        foreach (var path in new[] { "/Menu", "/Planner", $"/Menu/Details/{World.Alpha.MenuItemId}", "/Orders/MyOrders" })
        {
            await page.GotoAsync(path);
            await Expect(page).ToHaveURLAsync(App.Address + path);
            await Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "en");
            await FitsAsync(page);
        }
    }

    [Fact]
    public async Task Event_planner_guides_missing_details_and_hands_off_safely_in_chrome()
    {
        // 1. Anonymous visitor in Turkish default -> switch to English -> submit free-text prompt.
        var guest = await OpenAsync(english: false);
        await guest.GotoAsync("/Planner");
        await Expect(guest.Locator("html")).ToHaveAttributeAsync("lang", "tr");
        await CheckScreenAsync(guest, "planner-landing");

        await ClickAsync(guest, "EN · English");
        await Expect(guest.Locator("html")).ToHaveAttributeAsync("lang", "en");

        await guest.Locator("#planner-prompt").FillAsync("80 people, garden wedding, June, 15 vegetarians, 60,000 TL");
        await guest.GetByRole(AriaRole.Button, new() { Name = "Plan packages" }).ClickAsync();

        await Expect(guest.Locator(".planner-brief")).ToBeVisibleAsync();
        await Expect(guest.Locator(".planner-followup")).ToBeVisibleAsync();
        await Expect(guest.Locator("#missing-date")).ToBeVisibleAsync();
        await Expect(guest.Locator("#missing-district")).ToBeVisibleAsync();
        await Expect(guest.Locator("#missing-guests")).ToHaveCountAsync(0);
        await Expect(guest.Locator("#missing-budget")).ToHaveCountAsync(0);
        await CheckScreenAsync(guest, "planner-results");

        // 2. Complete ONLY the missing details (exact date + Ankara district) and re-plan.
        await guest.Locator("#missing-date").FillAsync(Browse.EventDay.ToString("yyyy-MM-dd"));
        await guest.Locator("#missing-district").SelectOptionAsync("Çankaya");
        await guest.GetByRole(AriaRole.Button, new() { Name = "Update plan" }).ClickAsync();

        await Expect(guest.Locator(".planner-followup")).ToHaveCountAsync(0);
        await Expect(guest.Locator(".planner-card").First).ToBeVisibleAsync();
        await Expect(guest.Locator(".planner-card-footer a[href*='/Account/Login?menu=']").First).ToBeVisibleAsync();

        // 3. Signed-in Customer hands off directly from /Planner to /Menu/Details/{id}.
        var customer = await SignInAsync(World.Customer);
        await customer.GotoAsync("/Planner");
        await customer.Locator("#planner-prompt").FillAsync("20 guests, Çankaya, 3000 TL");
        await customer.GetByRole(AriaRole.Button, new() { Name = "Plan packages" }).ClickAsync();

        var customize = customer.Locator($".planner-card-footer a[href='/Menu/Details/{World.Alpha.MenuItemId}']");
        await Expect(customize).ToBeVisibleAsync();
        await customize.ClickAsync();
        await Expect(customer).ToHaveURLAsync($"{App.Address}/Menu/Details/{World.Alpha.MenuItemId}");
    }

    [Fact]
    public async Task Event_planner_sample_catalog_fits_and_has_zero_errors_in_chrome()
    {
        await using var sampleApp = new App(realPort: true);
        using (var scope = sampleApp.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();
            App.EnsureThrowaway(db);
            await db.Database.EnsureCreatedAsync();
            await Project.Data.SampleData.AddAsync(db);
        }

        var errors = new List<string>();
        var context = await _chrome.NewContextAsync(new() { BaseURL = sampleApp.Address, IgnoreHTTPSErrors = true });
        var page = await context.NewPageAsync();
        page.PageError += (_, msg) => errors.Add(msg);
        page.Console += (_, msg) => { if (msg.Type == "error") errors.Add(msg.Text); };

        // 1. Turkish Home page with new Planner CTA & nav link.
        await page.GotoAsync("/");
        await Expect(page.Locator("a[href='/Planner']").First).ToBeVisibleAsync();
        await CheckScreenAsync(page, "home-p5");

        // 2. Turkish Planner landing & 80-guest garden wedding prompt.
        await page.GotoAsync("/Planner");
        await CheckScreenAsync(page, "planner-tr-landing");

        await page.Locator("#planner-prompt").FillAsync("80 kişi, bahçe düğünü, Haziran, 15 vejetaryen, 60.000 TL");
        await page.GetByRole(AriaRole.Button, new() { Name = "Paketleri planla" }).ClickAsync();
        await Expect(page.Locator(".planner-card").First).ToBeVisibleAsync();
        await CheckScreenAsync(page, "planner-tr-garden");

        // 3. Turkish corporate lunch with a future date showing Available + Within budget + unconfirmed allergens on Luna Banquet House.
        string futureDateTr = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(21)).ToString("dd.MM.yyyy");
        await page.Locator("#planner-prompt").FillAsync($"30 kişilik kurumsal öğle yemeği, Çankaya, {futureDateTr}, 45.000 TL");
        await page.GetByRole(AriaRole.Button, new() { Name = "Paketleri planla" }).ClickAsync();
        await Expect(page.GetByText("6 seçenekte alerjen bilgisi firma tarafından henüz onaylanmadı")).ToBeVisibleAsync();
        await Expect(page.Locator(".planner-pill-ok", new() { HasText = "Müsait" }).First).ToBeVisibleAsync();
        await CheckScreenAsync(page, "planner-tr-unconfirmed");

        // 4. English Planner results for portfolio screenshot & EN audit.
        await context.AddCookiesAsync([new Cookie { Name = "Velsoir.Language", Value = "en", Url = sampleApp.Address }]);
        await page.GotoAsync("/Planner");
        await page.Locator("#planner-prompt").FillAsync("80 people, garden wedding, June, 15 vegetarians, 60,000 TL");
        await page.GetByRole(AriaRole.Button, new() { Name = "Plan packages" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Opal Garden Vegetarian Package" })).ToBeVisibleAsync();
        await CheckScreenAsync(page, "planner-en-garden");

        Assert.Empty(errors);
    }

    private static async Task FitsAsync(IPage page)
    {
        var overflow = await page.EvaluateAsync<int>("async () => { await document.fonts.ready; return document.documentElement.scrollWidth - innerWidth; }");
        Assert.True(overflow <= 0, $"{page.Url} overflows by {overflow}px");
    }

    private async Task<IPage> OpenAsync(bool english = true)
    {
        var context = await _chrome.NewContextAsync(new()
        {
            BaseURL = App.Address,
            IgnoreHTTPSErrors = true
        });

        if (english)
            await context.AddCookiesAsync([new Cookie { Name = "Velsoir.Language", Value = "en", Url = App.Address }]);
        return await context.NewPageAsync();
    }

    private async Task<IPage> SignInAsync(User user, string password = World.Password)
    {
        var page = await OpenAsync();
        await page.GotoAsync("/Account/Login");
        await page.GetByLabel("Email").FillAsync(user.Email);
        await page.GetByLabel("Password").FillAsync(password);
        await ClickAsync(page, "Continue");
        await Expect(page).Not.ToHaveURLAsync(new Regex("/Account/Login"));
        return page;
    }

    /// <summary>20 guests, 8 of them with fish.</summary>
    /// <param name="pay">What to do on the payment company's page, if not just pay.</param>
    private async Task BookAsync(IPage page, Func<IPage, Task>? pay = null)
    {
        pay ??= p => ClickAsync(p, "Pay");

        await page.GotoAsync($"/Menu/Details/{World.Alpha.MenuItemId}");
        await page.Locator("#packageGuestCount").FillAsync("20");
        await page.Locator($"[name='optionQuantities[{World.Chicken.CustomizationOptionId}]']").FillAsync("12");
        await page.Locator($"[name='optionQuantities[{World.Fish.CustomizationOptionId}]']").FillAsync("8");
        await Expect(page.GetByText("Selection total: 20 / 20 guests")).ToBeVisibleAsync();
        await ClickAsync(page, "Add Package to Cart");

        await page.GotoAsync("/Cart");
        await page.GetByRole(AriaRole.Link, new() { Name = "Proceed to Checkout" }).ClickAsync();
        await page.Locator("[name='Event.Date']").FillAsync(Browse.EventDay.ToString("yyyy-MM-dd"));
        await page.GetByLabel("Start time").FillAsync("18:30");
        await page.GetByLabel("District in Ankara").SelectOptionAsync("Çankaya");
        await page.Locator("[name='Event.Address']").FillAsync("Test Street 1");
        await page.GetByLabel("Contact name").FillAsync("Deniz Yilmaz");
        await page.GetByLabel("Contact phone").FillAsync("0500 000 00 00");
        await ClickAsync(page, "Continue to payment");
        await pay(page);
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Order Placed" })).ToBeVisibleAsync();

        await page.GotoAsync("/Orders/MyOrders");
        await ExpectStatusAsync(page, "Waiting for the caterer");
    }

    private static ILocator Button(IPage page, string name) =>
        page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private static Task ClickAsync(IPage page, string button) => Button(page, button).ClickAsync();

    private static Task ExpectStatusAsync(IPage page, string status) =>
        Expect(page.Locator("p", new() { HasText = "Status:" }).Locator("strong").First).ToHaveTextAsync(status);
}
