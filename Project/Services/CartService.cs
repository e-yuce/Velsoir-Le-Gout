using System.Text.Json;
using Project.ViewModels;

namespace Project.Services
{
    public class CartService : ICartService
    {
        private const string CartCookieName = "VelsoirCart";

        private readonly IHttpContextAccessor _httpContextAccessor;

        public CartService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public List<CartCookieItem> GetCartItems()
        {
            var httpContext = _httpContextAccessor.HttpContext;

            if (httpContext == null)
            {
                return new List<CartCookieItem>();
            }

            string? cartJson = httpContext.Request.Cookies[CartCookieName];

            if (string.IsNullOrWhiteSpace(cartJson))
            {
                return new List<CartCookieItem>();
            }

            try
            {
                var cartItems = JsonSerializer.Deserialize<List<CartCookieItem>>(cartJson);
                return cartItems ?? new List<CartCookieItem>();
            }
            catch
            {
                return new List<CartCookieItem>();
            }
        }

        public void SaveCartItems(List<CartCookieItem> cartItems)
        {
            var httpContext = _httpContextAccessor.HttpContext;

            if (httpContext == null)
            {
                return;
            }

            string cartJson = JsonSerializer.Serialize(cartItems);

            var cookieOptions = new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddDays(7),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Strict,
                Secure = httpContext.Request.IsHttps
            };

            httpContext.Response.Cookies.Append(CartCookieName, cartJson, cookieOptions);
        }

        public void AddToCart(CartCookieItem item)
        {
            var cartItems = GetCartItems();

            if (string.IsNullOrWhiteSpace(item.CartItemId))
            {
                item.CartItemId = Guid.NewGuid().ToString();
            }

            cartItems.Add(item);
            SaveCartItems(cartItems);
        }

        public void AddItem(CartCookieItem item)
        {
            AddToCart(item);
        }

        public void UpdateQuantity(string cartItemId, int quantity)
        {
            var cartItems = GetCartItems();

            var item = cartItems.FirstOrDefault(i => i.CartItemId == cartItemId);

            if (item == null)
            {
                return;
            }

            item.Quantity = quantity;
            SaveCartItems(cartItems);
        }

        public void RemoveFromCart(string cartItemId)
        {
            var cartItems = GetCartItems();

            var item = cartItems.FirstOrDefault(i => i.CartItemId == cartItemId);

            if (item == null)
            {
                return;
            }

            cartItems.Remove(item);
            SaveCartItems(cartItems);
        }

        public void RemoveItem(string cartItemId)
        {
            RemoveFromCart(cartItemId);
        }

        public void ClearCart()
        {
            var httpContext = _httpContextAccessor.HttpContext;

            if (httpContext == null)
            {
                return;
            }

            httpContext.Response.Cookies.Delete(CartCookieName);
        }
    }
}