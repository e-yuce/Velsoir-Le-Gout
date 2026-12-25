namespace Project.Services
{
    /// <summary>What the payment provider tells the site about a payment or a refund.</summary>
    public record Notice(string Type, DateTimeOffset Timestamp, NoticeData Data)
    {
        public const string PaymentSucceeded = "payment.succeeded";
        public const string PaymentFailed = "payment.failed";
        public const string RefundSucceeded = "refund.succeeded";
    }

    public record NoticeData(int PaymentId, decimal Amount, string Currency, int? RefundId = null);
}
