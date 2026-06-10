namespace Project.ViewModels
{
    public class CartCookieItem
    {
        public string CartItemId { get; set; } = Guid.NewGuid().ToString();

        public int MenuItemId { get; set; }

        public int Quantity { get; set; }

        public List<int> SelectedCustomizationOptionIds { get; set; } = new List<int>();

        public Dictionary<int, int> CustomizationOptionQuantities { get; set; } = new Dictionary<int, int>();
    }
}