using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Project.Models;
using Project.Services;

namespace Velsoir.Tests;

/// <summary>The real app against a throwaway SQL Server database.</summary>
public sealed class App : WebApplicationFactory<Program>
{
    private readonly bool _twoFactor;
    private readonly bool _realPort;
    private readonly string _webRoot = Directory.CreateTempSubdirectory("velsoir-web-").FullName;

    /// <param name="realPort">Listens on a free HTTPS port, for tests that use a real browser.</param>
    public App(bool twoFactor = false, bool realPort = false)
    {
        _twoFactor = twoFactor;
        _realPort = realPort;

        if (realPort)
        {
            UseKestrel(options => options.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps(Certificate())));
        }

        string server = Environment.GetEnvironmentVariable("VELSOIR_TEST_SQL")
            ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

        ConnectionString = new SqlConnectionStringBuilder(server)
        {
            InitialCatalog = $"VelsoirTest_{Guid.NewGuid():N}"
        }.ConnectionString;
    }

    public string ConnectionString { get; }
    public string WebRoot => _webRoot;

    /// <summary>Where a real browser finds the app.</summary>
    public string Address => Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();

    public World World { get; private set; } = null!;
    public FakeEmail Email { get; } = new();
    public TestClock Clock { get; } = new();
    public NoticeLine Notices { get; } = new();

    public async Task CreateDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();
        EnsureThrowaway(db);

        await db.Database.EnsureCreatedAsync();
        World = await World.SeedAsync(db);
    }

    // These tests create and delete databases, so never let them touch a real one.
    public static void EnsureThrowaway(VelsoirLeGoutContext db)
    {
        string name = db.Database.GetDbConnection().Database;

        if (!name.StartsWith("VelsoirTest_", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Refusing to run tests against database '{name}'.");
        }
    }

    public async Task<T> DbAsync<T>(Func<VelsoirLeGoutContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>());
    }

    public HttpClient Browser(bool english = true)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        if (english) client.DefaultRequestHeaders.Add("Cookie", "Velsoir.Language=en");
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // A real browser needs the site's own styles and scripts. The other tests must not write uploads there.
        if (!_realPort)
        {
            builder.UseWebRoot(_webRoot);
        }

        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("SiteUrl", "https://velsoir.test");
        builder.UseSetting("Security:EnableTwoFactor", _twoFactor ? "true" : "false");
        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IEmailService>(Email);
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IStartupFilter, FixedRemoteIp>();
            services.AddHttpClient(nameof(DemoPay)).ConfigurePrimaryHttpMessageHandler(() => new NoticeLine.Handler(
                Notices,
                _realPort
                    ? new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                    }
                    : Server.CreateHandler()));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();
            EnsureThrowaway(db);
            await db.Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
        Directory.Delete(_webRoot, recursive: true);
    }

    private static X509Certificate2 Certificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));

        // Windows cannot serve HTTPS with a key that exists only in memory.
        return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pfx), null);
    }

    // TestServer has no client address, and without one forwarded headers are trusted.
    private sealed class FixedRemoteIp : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, proceed) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");
                return proceed(context);
            });

            next(app);
        };
    }
}

public sealed class FakeEmail : IEmailService
{
    public List<(string To, string Subject, string Body)> Sent { get; } = [];

    public Task SendAsync(string toEmail, string subject, string body)
    {
        lock (Sent)
        {
            Sent.Add((toEmail, subject, body));
        }

        return Task.CompletedTask;
    }

    public int CountFor(string to)
    {
        lock (Sent)
        {
            return Sent.Count(m => m.To == to);
        }
    }

    /// <summary>Account emails go out in the background, so they can arrive just after the page.</summary>
    public async Task<(string To, string Subject, string Body)> WaitForAsync(string to)
    {
        for (int i = 0; i < 100 && CountFor(to) == 0; i++)
        {
            await Task.Delay(50);
        }

        lock (Sent)
        {
            return Sent.Last(m => m.To == to);
        }
    }
}

public sealed class TestClock : TimeProvider
{
    public TimeSpan Offset { get; set; }

    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow + Offset;

    // Waits are 50 times shorter, so a notice that comes 15 seconds late takes 0.3 seconds here.
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        base.CreateTimer(callback, state, dueTime > TimeSpan.Zero ? dueTime / 50 : dueTime, period);
}

/// <summary>The line between the payment company and the site. Tests can listen in or cut it.</summary>
public sealed class NoticeLine
{
    public List<(string Id, string Timestamp, string Signature, byte[] Body)> Sent { get; } = [];
    public bool IsCut { get; set; }

    public sealed class Handler(NoticeLine line, HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            byte[] body = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
            string Header(string name) => request.Headers.GetValues(name).Single();

            lock (line.Sent)
            {
                line.Sent.Add((
                    Header(NoticeSignature.IdHeader),
                    Header(NoticeSignature.TimestampHeader),
                    Header(NoticeSignature.SignatureHeader),
                    body));
            }

            return line.IsCut
                ? throw new HttpRequestException("The line is cut")
                : await base.SendAsync(request, cancellationToken);
        }
    }
}

public abstract class AppTest : IAsyncLifetime
{
    protected App App { get; private set; } = null!;
    protected World World => App.World;
    protected virtual bool TwoFactor => false;
    protected virtual bool RealPort => false;

    public virtual async ValueTask InitializeAsync()
    {
        App = new App(TwoFactor, RealPort);
        await App.CreateDatabaseAsync();
    }

    public virtual async ValueTask DisposeAsync() => await App.DisposeAsync();
}
