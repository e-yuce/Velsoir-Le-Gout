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
        AlreadyPlaced,
        NotAvailable
    }

    /// <param name="Problem">What to tell the customer when a caterer cannot take the event.</param>
    public record CheckoutResult(CheckoutOutcome Outcome, List<Order> Orders, string? Problem = null);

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
        /// <param name="details">Must already be validated.</param>
        public async Task<CheckoutResult> PlaceOrdersAsync(int userId, EventDetailsViewModel details, decimal? expectedTotal)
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

            // Always in the same order, so two carts with the same caterers cannot block each other.
            foreach (int catererProfileId in cart.Items.Select(i => i.CatererProfileId).Distinct().Order())
            {
                if (await FindProblemAsync(catererProfileId, details) is { } problem)
                {
                    return new CheckoutResult(CheckoutOutcome.NotAvailable, [], problem);
                }
            }

            DateTime now = _clock.GetUtcNow().UtcDateTime;
            var orders = cart.Items
                .GroupBy(i => i.CatererProfileId)
                .Select(items => BuildOrder(userId, items.Key, items.ToList(), details, now))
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

        private async Task<string?> FindProblemAsync(int catererProfileId, EventDetailsViewModel details)
        {
            DateOnly date = details.Date!.Value;

            // The lock lasts until the transaction ends, so only one customer at a time can count and take a slot.
            var caterer = await _context.CatererProfiles
                .FromSql($"SELECT * FROM CatererProfiles WITH (UPDLOCK) WHERE CatererProfileId = {catererProfileId}")
                .AsNoTracking()
                .SingleAsync();

            bool isBlocked = await _context.CatererBlockedDates
                .AnyAsync(b => b.CatererProfileId == catererProfileId && b.Date == date);

            DateTime dayStart = Istanbul.ToUtc(date, TimeOnly.MinValue);
            DateTime dayEnd = Istanbul.ToUtc(date.AddDays(1), TimeOnly.MinValue);
            int eventsThatDay = await _context.Orders.CountAsync(o =>
                o.CatererProfileId == catererProfileId &&
                o.EventAt >= dayStart && o.EventAt < dayEnd &&
                !BookingRules.FreesTheDay.Contains(o.OrderStatus));

            return BookingRules.Check(
                caterer, date, details.Time!.Value, details.District!, isBlocked, eventsThatDay, _clock);
        }

        private static Order BuildOrder(
            int userId, int catererProfileId, List<CartItemViewModel> items, EventDetailsViewModel details, DateTime now) =>
            new()
            {
                UserId = userId,
                CatererProfileId = catererProfileId,
                TotalPrice = items.Sum(i => i.Subtotal),
                OrderStatus = OrderStatus.AwaitingCaterer,
                PaymentStatus = PaymentStatus.Paid,
                PaymentMethod = "Demo (no real payment)",
                CreatedAt = now,
                EventAt = Istanbul.ToUtc(details.Date!.Value, details.Time!.Value),
                EventDistrict = details.District!,
                EventAddress = details.Address!.Trim(),
                ContactName = details.ContactName!.Trim(),
                ContactPhone = details.ContactPhone!.Trim(),
                EventNotes = details.Notes?.Trim(),
                // The demo payment always succeeds at once, so both steps happen here.
                StatusChanges =
                [
                    new OrderStatusChange
                    {
                        ToStatus = OrderStatus.AwaitingPayment,
                        ChangedByUserId = userId,
                        ChangedAt = now
                    },
                    new OrderStatusChange
                    {
                        FromStatus = OrderStatus.AwaitingPayment,
                        ToStatus = OrderStatus.AwaitingCaterer,
                        ChangedByUserId = userId,
                        ChangedAt = now
                    }
                ],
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
                        Allergens = option.Allergens,
                        PriceChange = option.PriceChange,
                        Quantity = option.Quantity
                    }).ToList()
                }).ToList()
            };
    }
}
