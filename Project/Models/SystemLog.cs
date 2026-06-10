using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class SystemLog
{
    public int SystemLogId { get; set; }

    public string EventType { get; set; } = null!;

    public string Message { get; set; } = null!;

    public int? UserId { get; set; }

    public string? UserEmail { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User? User { get; set; }
}
