using Microsoft.AspNetCore.Mvc;
using Project.Services;

namespace Project.Controllers
{
    /// <summary>Where the payment provider reports what happened. The signature takes the place of a login.</summary>
    public class PaymentNoticesController : Controller
    {
        private const int MaxBytes = 16 * 1024;
        private const int MaxIdLength = 100;

        private readonly PaymentService _payments;
        private readonly DemoPay _provider;
        private readonly TimeProvider _clock;
        private readonly ILogger<PaymentNoticesController> _logger;

        public PaymentNoticesController(
            PaymentService payments,
            DemoPay provider,
            TimeProvider clock,
            ILogger<PaymentNoticesController> logger)
        {
            _payments = payments;
            _provider = provider;
            _clock = clock;
            _logger = logger;
        }

        [HttpPost]
        [RequestSizeLimit(MaxBytes)]
        public async Task<IActionResult> Index()
        {
            using var buffer = new MemoryStream();
            await Request.Body.CopyToAsync(buffer);
            byte[] body = buffer.ToArray();

            string? id = Request.Headers[NoticeSignature.IdHeader];

            if (!NoticeSignature.IsValid(
                _provider.Secret,
                id,
                Request.Headers[NoticeSignature.TimestampHeader],
                Request.Headers[NoticeSignature.SignatureHeader],
                body,
                _clock.GetUtcNow()))
            {
                // Not in the activity log: anyone can send these, and they would fill the database.
                _logger.LogWarning("Refused a payment notice with a wrong signature or time");
                return Unauthorized();
            }

            return id!.Length <= MaxIdLength && await _payments.HandleAsync(id, body) ? NoContent() : BadRequest();
        }
    }
}
