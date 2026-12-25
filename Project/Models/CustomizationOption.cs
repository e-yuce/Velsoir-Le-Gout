using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class CustomizationOption
{
    public int CustomizationOptionId { get; set; }

    public int CustomizationGroupId { get; set; }

    public string OptionName { get; set; } = null!;

    public decimal PriceChange { get; set; }

    public bool IsDefault { get; set; }

    public bool IsAvailable { get; set; }

    public int DisplayOrder { get; set; }

    public string? Description { get; set; }

    /// <summary>What the caterer confirmed. Null means nobody has, which is not the same as none.</summary>
    public List<Allergen>? Allergens { get; set; }

    public virtual CustomizationGroup CustomizationGroup { get; set; } = null!;

    public virtual ICollection<OrderItemCustomization> OrderItemCustomizations { get; set; } = new List<OrderItemCustomization>();
}
