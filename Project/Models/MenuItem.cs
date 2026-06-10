using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class MenuItem
{
    public int MenuItemId { get; set; }

    public int CatererProfileId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public decimal BasePrice { get; set; }

    public string ImagePath { get; set; } = null!;

    public bool IsAvailable { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int MinimumOrderQuantity { get; set; }

    public virtual CatererProfile CatererProfile { get; set; } = null!;

    public virtual ICollection<CustomizationGroup> CustomizationGroups { get; set; } = new List<CustomizationGroup>();

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
