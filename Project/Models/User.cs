using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class User
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string? Phone { get; set; }

    public int RoleId { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsActive { get; set; }

    public bool EmailConfirmed { get; set; }

    /// <summary>Changes with the password. Sessions and emailed links with an older value stop working.</summary>
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();

    public string? Address { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public decimal? MaxDistanceKm { get; set; }

    public virtual ICollection<CatererNotification> CatererNotifications { get; set; } = new List<CatererNotification>();

    public virtual CatererProfile? CatererProfile { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();

    public virtual Role Role { get; set; } = null!;

    public virtual ICollection<SystemLog> SystemLogs { get; set; } = new List<SystemLog>();
}
