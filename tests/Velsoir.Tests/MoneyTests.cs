using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Project.Models;

namespace Velsoir.Tests;

public class MoneyTests : AppTest
{
    // 20 guests: 20 x 100 base + 8 fish x 20 + salad for all 20 x 10.
    private const decimal AlphaTotal = 2360m;

    [Fact]
    public async Task Checkout_asks_for_no_card_data()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);

        string page = await customer.GetStringAsync("/Payment/Checkout");
        await customer.PostAsync("/Payment/Checkout");

        Assert.DoesNotContain("CardNumber", page);
        Assert.DoesNotContain("Cvv", page);
        Assert.Equal(AlphaTotal, await App.DbAsync(db => db.Orders.Select(o => o.TotalPrice).SingleAsync()));
    }

    [Fact]
    public async Task Each_caterer_gets_their_own_order()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.AddBetaAsync(World);
        await customer.CheckoutAsync();

        var orders = await App.DbAsync(db => db.Orders.Include(o => o.OrderItems).ToListAsync());
        Assert.Equal(new[] { 2000m, AlphaTotal }, orders.Select(o => o.TotalPrice).Order());

        var beta = await App.SignInAsync("b@test.local");
        int alphaOrder = orders.Single(o => o.TotalPrice == AlphaTotal).OrderId;

        Assert.DoesNotContain("Alpha Feast", await beta.GetStringAsync("/CatererOrders"));
        Assert.NotEqual(HttpStatusCode.OK, (await beta.GetAsync($"/Documents/Receipt?orderId={alphaOrder}")).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await beta.GetAsync($"/Documents/Agreement?orderId={alphaOrder}")).StatusCode);
    }

    [Fact]
    public async Task A_failed_checkout_saves_nothing()
    {
        await App.DbAsync(db => db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE OrderItems ADD CONSTRAINT CK_Test_NoBeta CHECK (MenuItemName <> 'Beta Banquet')"));
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.AddBetaAsync(World);

        await customer.CheckoutAsync();

        Assert.Equal(0, await App.DbAsync(db => db.Orders.CountAsync()));
        Assert.Equal(0, await App.DbAsync(db => db.OrderItems.CountAsync()));
        Assert.Contains("Alpha Feast", await customer.GetStringAsync("/Cart"));
    }

    [Fact]
    public async Task Submitting_checkout_twice_at_once_creates_one_order()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => customer.CheckoutAsync()));

        Assert.Equal(1, await App.DbAsync(db => db.Orders.CountAsync()));
    }

    [Fact]
    public async Task A_split_group_is_priced_per_portion_whatever_it_is_called()
    {
        await RenameGroupAsync(World.Chicken, "Main Course and Side");
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);

        await customer.CheckoutAsync();

        Assert.Equal(AlphaTotal, await App.DbAsync(db => db.Orders.Select(o => o.TotalPrice).SingleAsync()));
    }

    [Fact]
    public async Task A_group_for_every_guest_stays_one_when_renamed()
    {
        await RenameGroupAsync(World.Salad, "Meze");
        var customer = await App.SignInAsync(World.Customer.Email);

        string page = await customer.GetStringAsync($"/Menu/Details/{World.Alpha.MenuItemId}");

        Assert.DoesNotContain($"optionQuantities[{World.Salad.CustomizationOptionId}]", page);
    }

    [Theory]
    [InlineData("a@test.local", "/Caterer/AddCustomizationOption")]
    [InlineData("admin@test.local", "/Admin/AddCustomizationOption")]
    public async Task An_option_cannot_have_a_negative_price(string email, string url)
    {
        var editor = await App.SignInAsync(email);

        await editor.PostAsync(url,
            ("menuItemId", World.Alpha.MenuItemId),
            ("customizationGroupId", World.Chicken.CustomizationGroupId),
            ("optionName", "Free money"), ("priceChange", -500),
            ("isDefault", false), ("isAvailable", true));

        Assert.False(await App.DbAsync(db => db.CustomizationOptions.AnyAsync(o => o.OptionName == "Free money")));
    }

    [Fact]
    public async Task Prices_are_read_the_same_on_a_turkish_server()
    {
        // Both must be set before the client exists for the culture to reach the server.
        App.Server.PreserveExecutionContext = true;
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        var caterer = await App.SignInAsync("a@test.local");

        await caterer.PostAsync("/Caterer/AddCustomizationOption",
            ("menuItemId", World.Alpha.MenuItemId),
            ("customizationGroupId", World.Chicken.CustomizationGroupId),
            ("optionName", "Duck"), ("priceChange", "55.00"),
            ("isDefault", false), ("isAvailable", true));

        Assert.Equal(55m, await App.DbAsync(db => db.CustomizationOptions
            .Where(o => o.OptionName == "Duck").Select(o => o.PriceChange).SingleAsync()));
    }

    [Theory]
    [InlineData("option hidden")]
    [InlineData("option deleted")]
    [InlineData("package disabled")]
    [InlineData("caterer unapproved")]
    public async Task A_package_that_changed_after_it_was_added_is_not_ordered(string change)
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        int salad = World.Salad.CustomizationOptionId;

        await App.DbAsync(db => change switch
        {
            "option hidden" => db.CustomizationOptions.Where(o => o.CustomizationOptionId == salad)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.IsAvailable, false)),
            "option deleted" => db.CustomizationOptions.Where(o => o.CustomizationOptionId == salad)
                .ExecuteDeleteAsync(),
            "package disabled" => db.MenuItems.Where(m => m.MenuItemId == World.Alpha.MenuItemId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false)),
            _ => db.CatererProfiles.Where(c => c.CatererProfileId == World.CatererA.CatererProfileId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsApproved, false))
        });

        await customer.CheckoutAsync();

        Assert.Equal(0, await App.DbAsync(db => db.Orders.CountAsync()));
    }

    [Fact]
    public async Task A_price_that_changed_since_checkout_was_shown_needs_confirming_again()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await App.DbAsync(db => db.MenuItems.Where(m => m.MenuItemId == World.Alpha.MenuItemId)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.BasePrice, 150m)));

        await customer.CheckoutAsync(expectedTotal: AlphaTotal);

        Assert.Equal(0, await App.DbAsync(db => db.Orders.CountAsync()));
    }

    [Fact]
    public async Task An_absurd_guest_count_is_refused()
    {
        var customer = await App.SignInAsync(World.Customer.Email);

        await customer.AddBetaAsync(World, guests: 10_000_000);

        Assert.Contains("Your cart is empty", await customer.GetStringAsync("/Cart"));
    }

    [Fact]
    public async Task The_caterer_is_told_about_a_new_order()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.CheckoutAsync();

        var notification = await App.DbAsync(db => db.CatererNotifications.SingleOrDefaultAsync());

        Assert.Equal(World.CatererA.CatererProfileId, notification?.CatererProfileId);
    }

    private Task<int> RenameGroupAsync(CustomizationOption member, string name) => App.DbAsync(db => db.CustomizationGroups
        .Where(g => g.CustomizationGroupId == member.CustomizationGroupId)
        .ExecuteUpdateAsync(s => s.SetProperty(g => g.GroupName, name)));
}

public class SchemaTests
{
    [Fact]
    public async Task Migrations_build_the_whole_schema_on_an_empty_database()
    {
        await using var app = new App();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();
        App.EnsureThrowaway(db);

        await db.Database.MigrateAsync();

        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(0, await db.CatererNotifications.CountAsync());
        Assert.Equal(0, await db.CustomizationOptions.CountAsync());
    }
}
