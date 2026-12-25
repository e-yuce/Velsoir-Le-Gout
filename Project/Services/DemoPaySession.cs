using System.Security.Cryptography;

namespace Project.Services
{
    /// <summary>What a visitor can make happen on the pretend payment page.</summary>
    public enum DemoPayChoice
    {
        Pay,
        Decline,
        PayWithDoubleNotice,
        PayWithLateNotice
    }

    public class DemoPaySession(int paymentId, decimal amount, DateTime expiresAt, string returnUrl)
    {
        private int _paid;

        public string Id { get; } = RandomNumberGenerator.GetHexString(32, lowercase: true);
        public int PaymentId { get; } = paymentId;
        public decimal Amount { get; } = amount;
        public DateTime ExpiresAt { get; } = expiresAt;
        public string ReturnUrl { get; } = returnUrl;
        public bool IsPaid => _paid == 1;

        /// <summary>True only for the first caller, so two clicks cannot pay twice.</summary>
        public bool TryPay() => Interlocked.Exchange(ref _paid, 1) == 0;
    }
}
