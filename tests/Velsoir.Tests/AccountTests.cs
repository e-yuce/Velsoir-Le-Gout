using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Velsoir.Tests;

public class AccountTests : AppTest
{
    private const string NewPassword = "Another-Passw0rd!";

    [Fact]
    public async Task Registering_does_not_reveal_who_has_an_account()
    {
        string fresh = await RegisterAsync("fresh@test.local");
        string taken = await RegisterAsync(World.Customer.Email);

        Assert.Contains("Check your email", fresh);
        Assert.Equal(fresh, taken);

        // The owner is told, and nothing about the account changes.
        Assert.Contains("already have an account", (await App.Email.WaitForAsync(World.Customer.Email)).Body);
        await App.SignInAsync(World.Customer.Email);
    }

    [Fact]
    public async Task A_new_account_works_only_after_the_email_is_confirmed()
    {
        await RegisterAsync("fresh@test.local");
        string link = Link((await App.Email.WaitForAsync("fresh@test.local")).Body);
        var visitor = App.Browser();

        Assert.Contains("confirm your email", await SignInPageAsync(visitor, "fresh@test.local", World.Password));

        // Mail scanners open links, so opening one must not be enough.
        Assert.Contains("Confirm", await visitor.GetStringAsync(link));
        Assert.Contains("confirm your email", await SignInPageAsync(visitor, "fresh@test.local", World.Password));

        await visitor.PostAsync("/Account/ConfirmEmail", ("token", Token(link)));
        await App.SignInAsync("fresh@test.local");
    }

    [Fact]
    public async Task A_reset_changes_the_password_once_and_ends_every_session()
    {
        var elsewhere = await App.SignInAsync(World.Customer.Email);
        var visitor = App.Browser();
        string token = await AskForResetAsync(visitor, World.Customer.Email);

        // A refused password does not use up the link.
        Assert.Equal(HttpStatusCode.OK, (await ResetAsync(visitor, token, "short")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await elsewhere.GetAsync("/Cart")).StatusCode);

        Assert.Equal(HttpStatusCode.Redirect, (await ResetAsync(visitor, token, NewPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.Redirect, (await elsewhere.GetAsync("/Cart")).StatusCode);
        Assert.Contains("Invalid email or password", await SignInPageAsync(visitor, World.Customer.Email, World.Password));
        await App.SignInAsync(World.Customer.Email, NewPassword);

        var again = await ResetAsync(visitor, token, "Third-Passw0rd!");
        Assert.Contains("no longer works", await again.Content.ReadAsStringAsync());
        await App.SignInAsync(World.Customer.Email, NewPassword);
    }

    [Theory]
    [InlineData(59, true)]
    [InlineData(61, false)]
    public async Task A_reset_link_expires_after_an_hour(int minutes, bool accepted)
    {
        var visitor = App.Browser();
        string token = await AskForResetAsync(visitor, World.Customer.Email);

        App.Clock.Offset = TimeSpan.FromMinutes(minutes);

        Assert.Equal(accepted ? HttpStatusCode.Redirect : HttpStatusCode.OK,
            (await ResetAsync(visitor, token, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Asking_for_a_reset_does_not_reveal_who_has_an_account()
    {
        string known = await AskAsync(World.Customer.Email);
        string unknown = await AskAsync("nobody@test.local");

        Assert.Contains("If an account", known);
        Assert.Equal(known, unknown);

        async Task<string> AskAsync(string email)
        {
            var response = await App.Browser().PostAsync("/Account/ForgotPassword", ("Email", email));
            return WithoutToken(await response.Content.ReadAsStringAsync()).Replace(email, "");
        }
    }

    [Fact]
    public async Task A_fake_host_header_does_not_end_up_in_the_link()
    {
        var attacker = App.Browser();
        string antiforgery = await attacker.TokenAsync();
        var request = new HttpRequestMessage(HttpMethod.Post, "/Account/ForgotPassword")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = World.Customer.Email,
                ["__RequestVerificationToken"] = antiforgery
            })
        };
        request.Headers.Host = "evil.test";
        request.Headers.Add("X-Forwarded-Host", "evil.test");

        await attacker.SendAsync(request);

        string body = (await App.Email.WaitForAsync(World.Customer.Email)).Body;
        Assert.Contains("https://velsoir.test/Account/ResetPassword", body);
        Assert.DoesNotContain("evil.test", body);
    }

    [Fact]
    public async Task A_confirmation_link_cannot_change_a_password()
    {
        await RegisterAsync("fresh@test.local");
        string token = Token(Link((await App.Email.WaitForAsync("fresh@test.local")).Body));

        var response = await ResetAsync(App.Browser(), token, NewPassword);

        Assert.Contains("no longer works", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_deactivated_account_cannot_be_reset()
    {
        var visitor = App.Browser();
        string token = await AskForResetAsync(visitor, World.Customer.Email);
        await App.DbAsync(db => db.Users.Where(u => u.UserId == World.Customer.UserId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false)));

        Assert.Equal(HttpStatusCode.OK, (await ResetAsync(visitor, token, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Nobody_can_flood_a_mailbox_with_reset_links()
    {
        var visitor = App.Browser();

        for (int i = 0; i < 5; i++)
        {
            await visitor.PostAsync("/Account/ForgotPassword", ("Email", World.Customer.Email));
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.Equal(3, App.Email.CountFor(World.Customer.Email));
    }

    [Fact]
    public async Task A_reset_lets_a_locked_out_person_back_in()
    {
        var visitor = App.Browser();

        for (int i = 0; i < 5; i++)
        {
            await SignInPageAsync(visitor, World.Customer.Email, "wrong");
        }

        Assert.Contains("Too many failed", await SignInPageAsync(visitor, World.Customer.Email, World.Password));

        await ResetAsync(visitor, await AskForResetAsync(visitor, World.Customer.Email), NewPassword);

        await App.SignInAsync(World.Customer.Email, NewPassword);
    }

    /// <returns>The page people see after registering.</returns>
    private async Task<string> RegisterAsync(string email)
    {
        int roleId = await App.DbAsync(db => db.Roles.Where(r => r.Name == "User").Select(r => r.RoleId).SingleAsync());
        var visitor = App.Browser();
        await visitor.GetAsync("/Account/Register");
        App.Clock.Offset += TimeSpan.FromSeconds(4);

        var response = await visitor.PostAsync("/Account/Register",
            ("FullName", "Fresh Person"), ("Email", email), ("RoleId", roleId),
            ("Password", World.Password), ("ConfirmPassword", World.Password), ("Website", ""));

        if (response.Headers.Location is { } next)
        {
            response = await visitor.GetAsync(next);
        }

        return WithoutToken(await response.Content.ReadAsStringAsync());
    }

    private async Task<string> AskForResetAsync(HttpClient client, string email)
    {
        await client.PostAsync("/Account/ForgotPassword", ("Email", email));
        return Token(Link((await App.Email.WaitForAsync(email)).Body));
    }

    private static Task<HttpResponseMessage> ResetAsync(HttpClient client, string token, string password) =>
        client.PostAsync("/Account/ResetPassword",
            ("Token", token), ("Password", password), ("ConfirmPassword", password));

    private static async Task<string> SignInPageAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsync("/Account/Login", ("Email", email), ("Password", password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    private static string Link(string body) => new Uri(Regex.Match(body, @"https://\S+").Value).PathAndQuery;

    private static string Token(string link) => Uri.UnescapeDataString(link.Split("token=")[1]);

    private static string WithoutToken(string html) =>
        Regex.Replace(html, "(name=\"__RequestVerificationToken\" type=\"hidden\" value=\")[^\"]+", "$1");
}
