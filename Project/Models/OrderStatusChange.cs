namespace Project.Models;

/// <summary>One line of an order's history. Rows are only ever added.</summary>
public class OrderStatusChange
{
    public int OrderStatusChangeId { get; set; }

    public int OrderId { get; set; }

    /// <summary>Null for the first line.</summary>
    public OrderStatus? FromStatus { get; set; }

    public OrderStatus ToStatus { get; set; }

    /// <summary>Null when nobody did it, such as an unpaid order that ran out of time.</summary>
    public int? ChangedByUserId { get; set; }

    public DateTime ChangedAt { get; set; }

    public string? Reason { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual User? ChangedByUser { get; set; }
}
