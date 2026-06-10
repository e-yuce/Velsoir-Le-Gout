using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public int UserId { get; set; }

    public decimal TotalPrice { get; set; }

    public string OrderStatus { get; set; } = null!;

    public string PaymentStatus { get; set; } = null!;

    public string? PaymentMethod { get; set; }

    public string? CardLastFour { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<CatererNotification> CatererNotifications { get; set; } = new List<CatererNotification>();

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();

    public virtual User User { get; set; } = null!;
}
