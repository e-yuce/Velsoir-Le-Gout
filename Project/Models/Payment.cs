namespace Project.Models;

/// <summary>What one checkout costs. It covers every order made from that cart.</summary>
public class Payment
{
    public int PaymentId { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>The customer can pay until this moment. Soon after it, unpaid orders are cancelled.</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Set only by a signed notice from the payment provider.</summary>
    public DateTime? PaidAt { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<PaymentNotice> Notices { get; set; } = new List<PaymentNotice>();
}

/// <summary>A notice that was already handled. Its id is the key, so the same one cannot count twice.</summary>
public class PaymentNotice
{
    public string PaymentNoticeId { get; set; } = null!;

    public int PaymentId { get; set; }

    public string Type { get; set; } = null!;

    public DateTime ReceivedAt { get; set; }
}

/// <summary>Money going back to the customer for one order.</summary>
public class Refund
{
    public int RefundId { get; set; }

    public int OrderId { get; set; }

    public decimal Amount { get; set; }

    public DateTime RequestedAt { get; set; }

    /// <summary>When the payment provider said the money was returned.</summary>
    public DateTime? CompletedAt { get; set; }

    public virtual Order Order { get; set; } = null!;
}
