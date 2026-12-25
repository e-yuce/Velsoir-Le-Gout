using Project.Models;

namespace Project.ViewModels
{
    public class CartSelectedOptionViewModel
    {
        public int CustomizationGroupId { get; set; }

        public int CustomizationOptionId { get; set; }

        public string GroupName { get; set; } = string.Empty;

        public string OptionName { get; set; } = string.Empty;

        public List<Allergen>? Allergens { get; set; }

        public decimal PriceChange { get; set; }

        public int Quantity { get; set; }

        public decimal LineTotal { get; set; }
    }
}