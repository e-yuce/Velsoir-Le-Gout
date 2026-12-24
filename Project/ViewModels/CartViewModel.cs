using Project.Services;

namespace Project.ViewModels
{
    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new List<CartItemViewModel>();

        public decimal TotalPrice { get; set; }

        public bool CanCheckout =>
            Items.Count > 0 &&
            Items.All(i => i.Problem == null) &&
            TotalPrice <= PackagePricing.MaxAmount;
    }
}
