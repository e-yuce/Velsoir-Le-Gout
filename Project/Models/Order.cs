using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace Project.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public int UserId { get; set; }

    public int CatererProfileId { get; set; }

    // Part of the video room name, so it has to be unguessable.
    public string RoomToken { get; set; } = RandomNumberGenerator.GetHexString(24, lowercase: true);

    public virtual CatererProfile CatererProfile { get; set; } = null!;

    public decimal TotalPrice { get; set; }

    public OrderStatus OrderStatus { get; set; }

    public PaymentStatus PaymentStatus { get; set; }

    public string? PaymentMethod { get; set; }

    public int PaymentId { get; set; }

    public virtual Payment Payment { get; set; } = null!;

    public virtual Refund? Refund { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>When the event starts, in UTC.</summary>
    public DateTime EventAt { get; set; }

    public string EventDistrict { get; set; } = "";

    public string EventAddress { get; set; } = "";

    public string ContactName { get; set; } = "";

    public string ContactPhone { get; set; } = "";

    public string? EventNotes { get; set; }

    public virtual ICollection<OrderStatusChange> StatusChanges { get; set; } = new List<OrderStatusChange>();

    public virtual ICollection<CatererNotification> CatererNotifications { get; set; } = new List<CatererNotification>();

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();

    public virtual User User { get; set; } = null!;
}
