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

    /// <summary>A day far enough away for any caterer.</summary>
    public static readonly DateOnly EventDay = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);

    /// <param name="change">Fields to send with another value than the usual one.</param>
    public static Task<HttpResponseMessage> CheckoutAsync(
        this HttpClient client, decimal? expectedTotal = null, params (string Name, object Value)[] change)
    {
        var fields = new Dictionary<string, object>
        {
            // The card fields are what the old form sent. A safe server ignores them.
            ["CardHolderName"] = "Test Person",
            ["CardNumber"] = "4242424242424242",
            ["ExpiryDate"] = "12/30",
            ["Cvv"] = "123",
            ["Event.Date"] = EventDay.ToString("yyyy-MM-dd"),
            ["Event.Time"] = "18:30",
            ["Event.District"] = "Çankaya",
            ["Event.Address"] = "Test Street 1",
            ["Event.ContactName"] = "Deniz Yilmaz",
            ["Event.ContactPhone"] = "0500 000 00 00"
        };

        if (expectedTotal is { } total)
        {
            fields["expectedTotal"] = total;
        }

        foreach (var (name, value) in change)
        {
            fields[name] = value;
        }

        return client.PostAsync("/Payment/Checkout", fields.Select(f => (f.Key, f.Value)).ToArray());
    }
}
