using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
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
        await page.GetByLabel("New password", new() { Exact = true }).FillAsync(newPassword);
        await page.GetByLabel("Repeat the new password").FillAsync(newPassword);
        await ClickAsync(page, "Save");
        await Expect(page.GetByText("Your password is changed.")).ToBeVisibleAsync();

        await SignInAsync(World.Customer, newPassword);
    }

    private async Task<IPage> OpenAsync()
    {
        var context = await _chrome.NewContextAsync(new()
        {
            BaseURL = App.Address,
            IgnoreHTTPSErrors = true
        });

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
