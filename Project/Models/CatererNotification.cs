using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class CatererNotification
{
    public int CatererNotificationId { get; set; }

    public int CatererProfileId { get; set; }

    public int? OrderId { get; set; }

    public int? SenderUserId { get; set; }

    public string NotificationType { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Message { get; set; } = null!;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? ActionUrl { get; set; }

    public virtual CatererProfile CatererProfile { get; set; } = null!;

    public virtual Order? Order { get; set; }

    public virtual User? SenderUser { get; set; }
}
