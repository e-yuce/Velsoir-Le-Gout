using System.Net;
using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Velsoir.Tests;

public class AllergenTests : AppTest
{
    private const string NotConfirmed = "Allergens not confirmed by the caterer";

    [Fact]
    public async Task Customers_see_what_the_caterer_confirmed()
    {
        var caterer = await App.SignInAsync("a@test.local");
        await SaveAsync(caterer, World.Fish, true, Allergen.Milk, Allergen.Fish);
        await SaveAsync(caterer, World.Salad, true);

        var customer = await App.SignInAsync(World.Customer.Email);
        string page = await customer.GetStringAsync($"/Menu/Details/{World.Alpha.MenuItemId}");

        Assert.Contains("Contains: Fish, Milk (confirmed by the caterer)", page);
        Assert.Contains("None of the 14 listed allergens (confirmed by the caterer)", page);
        // Nobody has said anything about the chicken.
        Assert.Contains(NotConfirmed, page);
    }

    [Theory]
    [InlineData(1, true, "")]
    [InlineData(1, true, "Something")]
    [InlineData(3, false, "")]
    [InlineData(3, false, "Something")]
    public async Task Every_way_of_choosing_an_option_shows_its_allergens(int max, bool forEveryone, string description)
    {
        await App.DbAsync(db => db.CustomizationGroups
            .Where(g => g.CustomizationGroupId == World.Salad.CustomizationGroupId)
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.MaxSelection, max).SetProperty(g => g.AppliesToAllGuests, forEveryone)));
        await App.DbAsync(db => db.CustomizationOptions
            .Where(o => o.CustomizationOptionId == World.Salad.CustomizationOptionId)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Description, description)));
        await SaveAsync(await App.SignInAsync("a@test.local"), World.Salad, true, Allergen.Celery);

        var customer = await App.SignInAsync(World.Customer.Email);

        Assert.Contains("Contains: Celery", await customer.GetStringAsync($"/Menu/Details/{World.Alpha.MenuItemId}"));
    }

    [Fact]
    public async Task Allergens_without_a_confirmation_are_refused()
    {
        var caterer = await App.SignInAsync("a@test.local");

        await SaveAsync(caterer, World.Fish, false, Allergen.Fish);

        Assert.Null((await FindAsync(World.Fish)).Allergens);
        Assert.Contains("confirm the allergens", await caterer.GetStringAsync($"/Caterer/ManageCustomizations/{World.Alpha.MenuItemId}"));
    }

    [Fact]
    public async Task An_unknown_allergen_is_refused_instead_of_dropped()
    {
        var caterer = await App.SignInAsync("a@test.local");

        await caterer.PostAsync("/Caterer/UpdateCustomizationOption",
            [.. Fields(World.Fish, true), ("allergens", "Fish"), ("allergens", "Kryptonite")]);

        Assert.Null((await FindAsync(World.Fish)).Allergens);
    }

    [Fact]
    public async Task Only_the_owner_can_confirm()
    {
        var response = await SaveAsync(await App.SignInAsync("b@test.local"), World.Fish, true);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null((await FindAsync(World.Fish)).Allergens);

        var admin = await App.SignInAsync(World.Admin.Email);
        await admin.PostAsync("/Admin/AddCustomizationOption",
            ("menuItemId", World.Alpha.MenuItemId), ("customizationGroupId", World.Fish.CustomizationGroupId),
            ("optionName", "Added by admin"), ("priceChange", 0), ("isDefault", "false"), ("isAvailable", "true"),
            ("allergens", "Fish"), ("allergensConfirmed", "true"));
        Assert.Null(await App.DbAsync(db => db.CustomizationOptions
            .Where(o => o.OptionName == "Added by admin").Select(o => o.Allergens).SingleAsync()));
    }

    [Fact]
    public async Task An_order_keeps_what_the_customer_was_told()
    {
        var caterer = await App.SignInAsync("a@test.local");
        await SaveAsync(caterer, World.Fish, true, Allergen.Fish);
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        Assert.Contains("Contains: Fish", await customer.GetStringAsync("/Cart"));
        Assert.Contains("Contains: Fish", await customer.GetStringAsync("/Payment/Checkout"));
        await customer.CheckoutAsync();

        await SaveAsync(caterer, World.Fish, true, Allergen.Fish, Allergen.Milk);

        string orders = await customer.GetStringAsync("/Orders/MyOrders");
        Assert.Contains("Contains: Fish (confirmed", orders);
        Assert.DoesNotContain("Contains: Fish, Milk", orders);
        Assert.Contains(NotConfirmed, orders);
    }

    [Theory]
    [InlineData("-5", "Fish")]
    [InlineData("100001", "Fish")]
    [InlineData("5", " ")]
    public async Task Changing_an_option_follows_the_same_rules_as_adding_one(string price, string name)
    {
        var caterer = await App.SignInAsync("a@test.local");

        await caterer.PostAsync("/Caterer/UpdateCustomizationOption",
            ("menuItemId", World.Alpha.MenuItemId), ("optionId", World.Fish.CustomizationOptionId),
            ("optionName", name), ("priceChange", price), ("isDefault", "false"), ("isAvailable", "true"));

        Assert.Equal(("Fish", 20m), ((await FindAsync(World.Fish)).OptionName, (await FindAsync(World.Fish)).PriceChange));
    }

    private Task<HttpResponseMessage> SaveAsync(
        HttpClient client, CustomizationOption option, bool confirmed, params Allergen[] allergens) =>
        client.PostAsync("/Caterer/UpdateCustomizationOption",
            [.. Fields(option, confirmed), .. allergens.Select(a => ("allergens", (object)a))]);

    private (string, object)[] Fields(CustomizationOption option, bool confirmed) =>
    [
        ("menuItemId", World.Alpha.MenuItemId),
        ("optionId", option.CustomizationOptionId),
        ("optionName", option.OptionName),
        ("priceChange", option.PriceChange),
        ("isDefault", "false"),
        ("isAvailable", "true"),
        ("allergensConfirmed", confirmed ? "true" : "false")
    ];

    private Task<CustomizationOption> FindAsync(CustomizationOption option) => App.DbAsync(db =>
        db.CustomizationOptions.SingleAsync(o => o.CustomizationOptionId == option.CustomizationOptionId));
}
