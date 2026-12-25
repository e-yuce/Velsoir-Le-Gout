namespace Project.Models;

/// <summary>A day, in Istanbul time, on which a caterer takes no events.</summary>
public class CatererBlockedDate
{
    public int CatererProfileId { get; set; }

    public DateOnly Date { get; set; }
}
