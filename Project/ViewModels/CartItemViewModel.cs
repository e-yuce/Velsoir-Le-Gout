using Project.Models;

namespace Project.ViewModels
{
    public class CartItemViewModel
    {
        public string CartItemId { get; set; } = string.Empty;

        public int MenuItemId { get; set; }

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

        public List<CustomizationOption> SelectedOptions { get; set; } = new List<CustomizationOption>();

        public List<CartSelectedOptionViewModel> SelectedOptionDetails { get; set; } = new List<CartSelectedOptionViewModel>();
    }
}