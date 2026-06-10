using Project.ViewModels;

namespace Project.Services
{
    public interface ICartService
    {
        List<CartCookieItem> GetCartItems();

        void SaveCartItems(List<CartCookieItem> cartItems);

        void AddToCart(CartCookieItem item);

        void AddItem(CartCookieItem item);

        void UpdateQuantity(string cartItemId, int quantity);

        void RemoveFromCart(string cartItemId);

        void RemoveItem(string cartItemId);

        void ClearCart();
    }
}