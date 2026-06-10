using Project.Models;

namespace Project.ViewModels
{
    public class AddToCartViewModel
    {
        public int MenuItemId { get; set; }

        public string MenuItemName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public decimal BasePrice { get; set; }

        public string ImagePath { get; set; } = string.Empty;

        public string CatererName { get; set; } = string.Empty;

        public int Quantity { get; set; } = 1;

        public List<int> SelectedCustomizationOptionIds { get; set; } = new List<int>();

        public List<CustomizationGroup> CustomizationGroups { get; set; } = new List<CustomizationGroup>();
    }
}