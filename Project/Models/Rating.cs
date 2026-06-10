using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class Rating
{
    public int RatingId { get; set; }

    public int UserId { get; set; }

    public int OrderId { get; set; }

    public int OrderItemId { get; set; }

    public int MenuItemId { get; set; }

    public int CatererProfileId { get; set; }

    public int MenuRating { get; set; }

    public int CatererRating { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual CatererProfile CatererProfile { get; set; } = null!;

    public virtual MenuItem MenuItem { get; set; } = null!;

    public virtual Order Order { get; set; } = null!;

    public virtual OrderItem OrderItem { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
