using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class OrderItemCustomization
{
    public int OrderItemCustomizationId { get; set; }

    public int OrderItemId { get; set; }

    public int? CustomizationOptionId { get; set; }

    public string OptionName { get; set; } = null!;

    public decimal PriceChange { get; set; }

    public int Quantity { get; set; }

    public virtual CustomizationOption? CustomizationOption { get; set; }

    public virtual OrderItem OrderItem { get; set; } = null!;
}
