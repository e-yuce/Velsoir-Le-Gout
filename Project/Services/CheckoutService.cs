using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.ViewModels;

namespace Project.Services
{
    public enum CheckoutOutcome
    {
        Placed,
        EmptyCart,
        NotOrderable,
        TotalChanged,
        AlreadyPlaced
    }

    public record CheckoutResult(CheckoutOutcome Outcome, List<Order> Orders);

    public class CheckoutService
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly ICartService _cartService;
        private readonly TimeProvider _clock;

        public CheckoutService(VelsoirLeGoutContext context, ICartService cartService, TimeProvider clock)
        {
            _context = context;
            _cartService = cartService;
            _clock = clock;
        }

        /// <summary>Turns the cart into one order per caterer. Saves everything or nothing.</summary>
        public async Task<CheckoutResult> PlaceOrdersAsync(int userId, decimal? expectedTotal)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var cart = await _cartService.GetCartAsync(userId);

            static CheckoutResult Refuse(CheckoutOutcome outcome) => new(outcome, []);

            if (cart.Items.Count == 0)
            {
                return Refuse(CheckoutOutcome.EmptyCart);
            }

            if (!cart.CanCheckout)
            {
                return Refuse(CheckoutOutcome.NotOrderable);
            }

            if (expectedTotal is { } expected && expected != cart.TotalPrice)
            {
                return Refuse(CheckoutOutcome.TotalChanged);
            }

            // Deleting the lines first makes a second submit of the same cart wait here, then find nothing.
            var lineIds = cart.Items.Select(i => i.CartItemId).ToList();
            int claimed = await _context.CartLines
                .Where(l => l.UserId == userId && lineIds.Contains(l.CartLineId))
                .ExecuteDeleteAsync();

            if (claimed != lineIds.Count)
            {
                return Refuse(CheckoutOutcome.AlreadyPlaced);
            }

            DateTime now = _clock.GetUtcNow().UtcDateTime;
            var orders = cart.Items
                .GroupBy(i => i.CatererProfileId)
                .Select(items => BuildOrder(userId, items.Key, items.ToList(), now))
                .ToList();

            _context.Orders.AddRange(orders);
            await _context.SaveChangesAsync();

            _context.CatererNotifications.AddRange(orders.Select(order => new CatererNotification
            {
                CatererProfileId = order.CatererProfileId,
                OrderId = order.OrderId,
                SenderUserId = userId,
                NotificationType = "OrderPlaced",
                Title = "New order",
                Message = $"You have a new order: #{order.OrderId}.",
                CreatedAt = now,
                ActionUrl = $"/CatererOrders?highlightOrderId={order.OrderId}"
            }));

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new CheckoutResult(CheckoutOutcome.Placed, orders);
        }

        private static Order BuildOrder(int userId, int catererProfileId, List<CartItemViewModel> items, DateTime now) =>
            new()
            {
                UserId = userId,
                CatererProfileId = catererProfileId,
                TotalPrice = items.Sum(i => i.Subtotal),
                OrderStatus = "Completed",
                PaymentStatus = "Paid",
                PaymentMethod = "Demo (no real payment)",
                CreatedAt = now,
                OrderItems = items.Select(item => new OrderItem
                {
                    MenuItemId = item.MenuItemId,
                    MenuItemName = item.MenuItemName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    CustomizationTotal = item.CustomizationTotal,
                    Subtotal = item.Subtotal,
                    OrderItemCustomizations = item.SelectedOptionDetails.Select(option => new OrderItemCustomization
                    {
                        CustomizationOptionId = option.CustomizationOptionId,
                        OptionName = option.OptionName,
                        PriceChange = option.PriceChange,
                        Quantity = option.Quantity
                    }).ToList()
                }).ToList()
            };
    }
}
