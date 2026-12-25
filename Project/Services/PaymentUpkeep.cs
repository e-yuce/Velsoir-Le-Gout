namespace Project.Services
{
    /// <summary>Once a minute: cancels orders that were not paid in time and repeats refunds that got no answer.</summary>
    public class PaymentUpkeep : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<PaymentUpkeep> _logger;

        public PaymentUpkeep(IServiceScopeFactory scopes, ILogger<PaymentUpkeep> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var payments = scope.ServiceProvider.GetRequiredService<PaymentService>();
                    await payments.CancelUnpaidAsync();
                    await payments.RepeatRefundsAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Payment upkeep failed. It runs again in a minute.");
                }
            }
        }
    }
}
