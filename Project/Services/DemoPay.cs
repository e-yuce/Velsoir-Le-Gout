using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace Project.Services
{
    /// <summary>
    /// A pretend payment company. It has its own page and tells the site what happened through signed HTTP
    /// notices, like a real one. It moves no money, asks for no card, and forgets everything on a restart.
    /// </summary>
    public class DemoPay
    {
        public const string Currency = "TRY";

        private static readonly TimeSpan LateNotice = TimeSpan.FromSeconds(15);

        private static readonly TimeSpan[] RetryAfter =
            [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2)];

        private readonly ConcurrentDictionary<int, DemoPaySession> _sessions = new();
        private readonly ConcurrentDictionary<int, Message> _refunds = new();
        private readonly IHttpClientFactory _http;
        private readonly IServer _server;
        private readonly IHostApplicationLifetime _lifetime;
        private readonly TimeProvider _clock;
        private readonly ILogger<DemoPay> _logger;

        public DemoPay(
            IHttpClientFactory http,
            IServer server,
            IHostApplicationLifetime lifetime,
            TimeProvider clock,
            ILogger<DemoPay> logger)
        {
            _http = http;
            _server = server;
            _lifetime = lifetime;
            _clock = clock;
            _logger = logger;
        }

        /// <summary>Shared with the site. New on every start, so there is none to keep safe or leak.</summary>
        public string Secret { get; } = NoticeSignature.NewSecret();

        /// <summary>Asking again for the same payment gives the same session, so it cannot be paid twice.</summary>
        public DemoPaySession Start(int paymentId, decimal amount, DateTime expiresAt, string returnUrl) =>
            _sessions.GetOrAdd(paymentId, _ => new DemoPaySession(paymentId, amount, expiresAt, returnUrl));

        public DemoPaySession? Find(string? id) => _sessions.Values.FirstOrDefault(s => s.Id == id);

        /// <summary>For showing where a payment stands. Only a notice marks an order as paid.</summary>
        public bool IsPaid(int paymentId) => _sessions.TryGetValue(paymentId, out var session) && session.IsPaid;

        public bool IsOver(DemoPaySession session) => session.ExpiresAt <= _clock.GetUtcNow().UtcDateTime;

        public async Task ChooseAsync(DemoPaySession session, DemoPayChoice choice)
        {
            if (session.IsPaid || IsOver(session))
            {
                return;
            }

            var data = new NoticeData(session.PaymentId, session.Amount, Currency);

            if (choice == DemoPayChoice.Decline)
            {
                await DeliverAsync(NewMessage(Notice.PaymentFailed, data));
                return;
            }

            if (!session.TryPay())
            {
                return;
            }

            var paid = NewMessage(Notice.PaymentSucceeded, data);

            if (choice == DemoPayChoice.PayWithLateNotice)
            {
                _ = DeliverLaterAsync(paid, [LateNotice, .. RetryAfter]);
                return;
            }

            await DeliverAsync(paid);

            if (choice == DemoPayChoice.PayWithDoubleNotice)
            {
                await DeliverAsync(paid);
            }
        }

        /// <summary>Asking again for the same refund repeats the notice and does not pay back twice.</summary>
        public Task RefundAsync(int paymentId, int refundId, decimal amount) =>
            DeliverAsync(_refunds.GetOrAdd(
                refundId,
                _ => NewMessage(Notice.RefundSucceeded, new NoticeData(paymentId, amount, Currency, refundId))));

        private Message NewMessage(string type, NoticeData data) => new(
            $"msg_{Guid.NewGuid():N}",
            JsonSerializer.SerializeToUtf8Bytes(new Notice(type, _clock.GetUtcNow(), data), JsonSerializerOptions.Web));

        private async Task DeliverAsync(Message message)
        {
            if (!await TrySendAsync(message))
            {
                _ = DeliverLaterAsync(message, RetryAfter);
            }
        }

        private async Task DeliverLaterAsync(Message message, TimeSpan[] waits)
        {
            foreach (var wait in waits)
            {
                await Task.Delay(wait, _clock, _lifetime.ApplicationStopping);

                if (await TrySendAsync(message))
                {
                    return;
                }
            }

            _logger.LogError("Gave up on payment notice {NoticeId}", message.Id);
        }

        private async Task<bool> TrySendAsync(Message message)
        {
            try
            {
                // The id stays the same on every attempt, the time does not.
                long now = _clock.GetUtcNow().ToUnixTimeSeconds();

                using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(SiteAddress(), "PaymentNotices"));
                request.Content = new ByteArrayContent(message.Body);
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                request.Headers.Add(NoticeSignature.IdHeader, message.Id);
                request.Headers.Add(NoticeSignature.TimestampHeader, now.ToString(CultureInfo.InvariantCulture));
                request.Headers.Add(
                    NoticeSignature.SignatureHeader, NoticeSignature.Sign(Secret, message.Id, now, message.Body));

                using var response = await _http.CreateClient(nameof(DemoPay)).SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Payment notice {NoticeId} got status {Status}", message.Id, (int)response.StatusCode);
                }

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Payment notice {NoticeId} could not be sent", message.Id);
                return false;
            }
        }

        // The address this app listens on. The one in the visitor's request could be made up.
        private Uri SiteAddress()
        {
            var addresses = _server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
            string address = addresses.OrderBy(a => a.StartsWith("https:")).FirstOrDefault() ?? "http://localhost";
            var parts = BindingAddress.Parse(address);
            string host = parts.Host is "+" or "*" or "[::]" or "0.0.0.0" ? "localhost" : parts.Host;

            return new Uri($"{parts.Scheme}://{host}:{parts.Port}");
        }

        private record Message(string Id, byte[] Body);
    }
}
