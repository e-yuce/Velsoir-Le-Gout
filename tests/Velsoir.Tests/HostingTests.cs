using System.Net;

namespace Velsoir.Tests;

public class HostingTests : AppTest
{
    [Fact]
    public async Task Health_is_ok_while_the_database_answers()
    {
        var response = await App.Browser().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_fails_when_the_database_is_missing()
    {
        await using var app = new App();

        var response = await app.Browser().GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    // The Docker demo runs on http://localhost, where an upgraded stylesheet or image never loads.
    [Fact]
    public async Task Only_https_pages_ask_the_browser_to_upgrade_requests()
    {
        var http = App.Browser();
        http.BaseAddress = new Uri("http://localhost");

        Assert.DoesNotContain("upgrade-insecure-requests", await PolicyAsync(http));
        Assert.Contains("upgrade-insecure-requests", await PolicyAsync(App.Browser()));
    }

    // Browsers apply this header to every port, so it would lock people out of other local projects too.
    [Fact]
    public async Task Localhost_is_never_pinned_to_https()
    {
        var response = await App.Browser().GetAsync("/");

        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task A_real_host_is_pinned_to_https()
    {
        var browser = App.Browser();
        browser.BaseAddress = new Uri("https://velsoir.example");

        var response = await browser.GetAsync("/");

        Assert.Equal("max-age=31536000; includeSubDomains",
            Assert.Single(response.Headers.GetValues("Strict-Transport-Security")));
    }

    [Fact]
    public async Task The_error_page_loads_without_developer_advice()
    {
        var response = await App.Browser().GetAsync("/Home/Error");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", await response.Content.ReadAsStringAsync());
    }

    private static async Task<string> PolicyAsync(HttpClient client)
    {
        var response = await client.GetAsync("/");
        return Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
    }
}
