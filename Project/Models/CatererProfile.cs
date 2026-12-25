using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class CatererProfile
{
    public int CatererProfileId { get; set; }

    public int UserId { get; set; }

    public string BrandName { get; set; } = null!;

    public string? Description { get; set; }

    public string? Address { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public string? ProfileImagePath { get; set; }

    public bool IsApproved { get; set; }

    public int MaxEventsPerDay { get; set; } = 2;

    public int LeadTimeDays { get; set; } = 3;

    /// <summary>Empty means the whole of Ankara.</summary>
    public List<string> ServedDistricts { get; set; } = [];

    public virtual ICollection<CatererBlockedDate> BlockedDates { get; set; } = new List<CatererBlockedDate>();

    public virtual ICollection<CatererNotification> CatererNotifications { get; set; } = new List<CatererNotification>();

    public virtual ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();

    public virtual User User { get; set; } = null!;
}
