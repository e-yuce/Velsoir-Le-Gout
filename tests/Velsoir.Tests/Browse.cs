using System.Net;
using System.Text.RegularExpressions;

namespace Velsoir.Tests;

/// <summary>The few things a person does in the browser, as HTTP calls.</summary>
public static class Browse
{
    public static async Task<string> TokenAsync(this HttpClient client, string page = "/Account/Login")
    {
        string html = await client.GetStringAsync(page);
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");

        Assert.True(match.Success, $"No antiforgery token on {page}");
        return match.Groups[1].Value;
    }

    public static async Task<HttpResponseMessage> PostAsync(
        this HttpClient client, string url, params (string Name, object Value)[] fields)
    {
        var form = fields
            .Select(f => KeyValuePair.Create(f.Name, Convert.ToString(f.Value, System.Globalization.CultureInfo.InvariantCulture)!))
            .Append(KeyValuePair.Create("__RequestVerificationToken", await client.TokenAsync()));

        return await client.PostAsync(url, new FormUrlEncodedContent(form));
    }

    public static async Task<HttpClient> SignInAsync(this App app, string email, string password = World.Password)
    {
        var client = app.Browser();
        var response = await client.PostAsync("/Account/Login", ("Email", email), ("Password", password));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    public static Task<HttpResponseMessage> AddAlphaAsync(
        this HttpClient client, World world, int guests = 20, int fish = 8) =>
        client.PostAsync("/Cart/Add",
            ("menuItemId", world.Alpha.MenuItemId),
            ("quantity", guests),
            ($"optionQuantities[{world.Chicken.CustomizationOptionId}]", guests - fish),
            ($"optionQuantities[{world.Fish.CustomizationOptionId}]", fish),
            ("selectedCustomizationOptionIds", world.Salad.CustomizationOptionId));

    public static Task<HttpResponseMessage> AddBetaAsync(this HttpClient client, World world, int guests = 10) =>
        client.PostAsync("/Cart/Add",
            ("menuItemId", world.Beta.MenuItemId),
            ("quantity", guests),
            ($"optionQuantities[{world.Lamb.CustomizationOptionId}]", guests));

    // The card fields are what the old form sent. A safe server ignores them.
    public static Task<HttpResponseMessage> CheckoutAsync(this HttpClient client, decimal? expectedTotal = null) =>
        client.PostAsync("/Payment/Checkout",
            [
                ("CardHolderName", "Test Person"),
                ("CardNumber", "4242424242424242"),
                ("ExpiryDate", "12/30"),
                ("Cvv", "123"),
                .. expectedTotal is { } total ? [("expectedTotal", (object)total)] : Array.Empty<(string, object)>()
            ]);
}
