using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class OrderItem
{
    public int OrderItemId { get; set; }

    public int OrderId { get; set; }

    public int MenuItemId { get; set; }

    public string MenuItemName { get; set; } = null!;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal CustomizationTotal { get; set; }

    public decimal Subtotal { get; set; }

    public virtual MenuItem MenuItem { get; set; } = null!;

    public virtual Order Order { get; set; } = null!;

    public virtual ICollection<OrderItemCustomization> OrderItemCustomizations { get; set; } = new List<OrderItemCustomization>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
