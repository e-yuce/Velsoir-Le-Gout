namespace Project.Models;

public partial class CartLine
{
    public int CartLineId { get; set; }

    public int UserId { get; set; }

    public int MenuItemId { get; set; }

    public int Guests { get; set; }

    // JSON of option id to portions. No foreign key on purpose: a deleted option must block checkout, not vanish.
    public string Selections { get; set; } = "{}";
}
