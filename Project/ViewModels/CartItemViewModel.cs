namespace Project.ViewModels
{
    public class CartItemViewModel
    {
        public int CartItemId { get; set; }

        public int MenuItemId { get; set; }

        public int CatererProfileId { get; set; }

        public string MenuItemName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string ImagePath { get; set; } = string.Empty;

        public string CatererName { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public int MinimumOrderQuantity { get; set; }

        public decimal BasePrice { get; set; }

        public decimal BaseTotal { get; set; }

        public decimal CustomizationTotal { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal Subtotal { get; set; }

        /// <summary>Why this line cannot be ordered, or null when it can.</summary>
        public string? Problem { get; set; }

        public List<CartSelectedOptionViewModel> SelectedOptionDetails { get; set; } = new List<CartSelectedOptionViewModel>();
    }
}
