using System.Threading.Channels;
using System.Threading.RateLimiting;

namespace Project.Services
{
    /// <summary>
    /// Sends account emails in the background, so a page takes equally long whether or not the account exists.
    /// </summary>
    public class AccountEmails : BackgroundService
    {
        private const int PerAddressAnHour = 3;
        private const int PerVisitorAnHour = 20;

        private readonly Channel<(string To, string Subject, string Body)> _waiting =
            Channel.CreateBounded<(string To, string Subject, string Body)>(500);

        private readonly PartitionedRateLimiter<string> _addresses = HourlyLimit(PerAddressAnHour);
        private readonly PartitionedRateLimiter<string> _visitors = HourlyLimit(PerVisitorAnHour);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<AccountEmails> _logger;

        public AccountEmails(IServiceScopeFactory scopes, ILogger<AccountEmails> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        public void Send(string to, string subject, string body)
        {
            if (!_waiting.Writer.TryWrite((to, subject, body)))
            {
                _logger.LogError("Too many account emails are waiting. Dropped: {Subject}", subject);
            }
        }

        /// <summary>For emails anyone can trigger without signing in. Silently stops when there are too many.</summary>
        public void SendLimited(string to, string subject, string body, string ipAddress)
        {
            if (_visitors.AttemptAcquire(ipAddress).IsAcquired &&
                _addresses.AttemptAcquire(to.ToLowerInvariant()).IsAcquired)
            {
                Send(to, subject, body);
                return;
            }

            _logger.LogWarning("Account email limit reached. Not sent: {Subject}", subject);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var (to, subject, body) in _waiting.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<IEmailService>().SendAsync(to, subject, body);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Could not send an account email: {Subject}", subject);
                }
            }
        }

        public override void Dispose()
        {
            _addresses.Dispose();
            _visitors.Dispose();
            base.Dispose();
        }

        private static PartitionedRateLimiter<string> HourlyLimit(int permits) =>
            PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetFixedWindowLimiter(
                key, _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromHours(1) }));
    }
}
