using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Project.Services
{
    public enum StepTiming
    {
        Any,
        BeforeEvent,
        AfterEventStarts
    }

    public record OrderStep(
        string Role, OrderStatus From, OrderStatus To, string Label,
        bool NeedsReason = false, StepTiming Timing = StepTiming.Any, bool AsksRefund = false)
    {
        /// <summary>Steps that call the event off or report a problem. The page asks twice before these.</summary>
        public bool IsBadNews => NeedsReason || BookingRules.FreesTheDay.Contains(To);
    }

    /// <summary>The one place where people change an order's status. Payments do it in <see cref="PaymentService"/>.</summary>
    public class OrderSteps
    {
        public const int MaxReasonLength = 500;

        private static readonly OrderStep[] All =
        [
            new("Caterer", OrderStatus.AwaitingCaterer, OrderStatus.Confirmed, "Accept order", Timing: StepTiming.BeforeEvent),
            new("Caterer", OrderStatus.AwaitingCaterer, OrderStatus.Declined, "Decline order", NeedsReason: true),
            new("Caterer", OrderStatus.Confirmed, OrderStatus.Preparing, "Start preparing"),
            new("Caterer", OrderStatus.Preparing, OrderStatus.Delivered, "Mark as delivered", Timing: StepTiming.AfterEventStarts),

            new("User", OrderStatus.AwaitingCaterer, OrderStatus.Cancelled, "Cancel order"),
            new("User", OrderStatus.Confirmed, OrderStatus.Cancelled, "Cancel order", Timing: StepTiming.BeforeEvent),
            new("User", OrderStatus.Confirmed, OrderStatus.Disputed, "Report a problem", NeedsReason: true, Timing: StepTiming.AfterEventStarts),
            new("User", OrderStatus.Preparing, OrderStatus.Disputed, "Report a problem", NeedsReason: true, Timing: StepTiming.AfterEventStarts),
            new("User", OrderStatus.Delivered, OrderStatus.Completed, "Everything arrived"),
            new("User", OrderStatus.Delivered, OrderStatus.Disputed, "Report a problem", NeedsReason: true),

            new("Admin", OrderStatus.Confirmed, OrderStatus.Cancelled, "Cancel order", NeedsReason: true),
            new("Admin", OrderStatus.Preparing, OrderStatus.Cancelled, "Cancel order", NeedsReason: true),
            new("Admin", OrderStatus.Delivered, OrderStatus.Completed, "Close order", NeedsReason: true),
            new("Admin", OrderStatus.Disputed, OrderStatus.Completed, "Close order", NeedsReason: true, AsksRefund: true),
            new("Admin", OrderStatus.Disputed, OrderStatus.Refunded, "Refund everything", NeedsReason: true)
        ];

        private readonly VelsoirLeGoutContext _context;
        private readonly DemoPay _provider;
        private readonly TimeProvider _clock;

        public OrderSteps(VelsoirLeGoutContext context, DemoPay provider, TimeProvider clock)
        {
            _context = context;
            _provider = provider;
            _clock = clock;
        }

        /// <summary>What this role can do with the order right now.</summary>
        public static IEnumerable<OrderStep> For(Order order, string role, TimeProvider clock)
        {
            bool started = order.EventAt <= clock.GetUtcNow().UtcDateTime;

            return All.Where(s =>
                s.Role == role &&
                s.From == order.OrderStatus &&
                (s.Timing == StepTiming.Any || s.Timing == StepTiming.AfterEventStarts == started));
        }

        /// <summary>Takes the step and returns null, or changes nothing and returns why.</summary>
        /// <param name="order">Must already be checked to belong to this user.</param>
        /// <param name="partialRefund">Only for steps that ask for it. Calling an order off always gives everything back.</param>
        public async Task<string?> MoveAsync(
            Order order, OrderStatus to, string role, int userId, string? reason, decimal? partialRefund = null)
        {
            var step = For(order, role, _clock).FirstOrDefault(s => s.To == to);
            reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

            if (step == null)
            {
                return "This is not possible for the order right now.";
            }

            if (step.NeedsReason && reason == null)
            {
                return "Please give a reason.";
            }

            if (reason?.Length > MaxReasonLength)
            {
                return $"Keep the reason under {MaxReasonLength} characters.";
            }

            decimal refundAmount = 0;

            if (step.AsksRefund && partialRefund is { } part)
            {
                if (part < 0 || part >= order.TotalPrice || decimal.Round(part, 2) != part)
                {
                    return "The refund must be less than the order total, with at most two decimals.";
                }

                refundAmount = part;
            }
            else if (BookingRules.FreesTheDay.Contains(to))
            {
                refundAmount = order.TotalPrice;
            }

            DateTime now = _clock.GetUtcNow().UtcDateTime;

            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Checking the old status in the update itself means only one of two simultaneous steps can win.
            int updated = await _context.Orders
                .Where(o => o.OrderId == order.OrderId && o.OrderStatus == step.From)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.OrderStatus, to));

            if (updated == 0)
            {
                return "The order has just changed. Check it and try again.";
            }

            _context.OrderStatusChanges.Add(new OrderStatusChange
            {
                OrderId = order.OrderId,
                FromStatus = step.From,
                ToStatus = to,
                ChangedByUserId = userId,
                ChangedAt = now,
                Reason = reason
            });

            Refund? refund = null;

            if (refundAmount > 0 && order.PaymentStatus == PaymentStatus.Paid)
            {
                refund = new Refund { OrderId = order.OrderId, Amount = refundAmount, RequestedAt = now };
                _context.Refunds.Add(refund);
            }

            if (role != "Caterer")
            {
                _context.CatererNotifications.Add(new CatererNotification
                {
                    CatererProfileId = order.CatererProfileId,
                    OrderId = order.OrderId,
                    SenderUserId = userId,
                    NotificationType = $"Order{to}",
                    Title = $"Order {to.Label().ToLowerInvariant()}",
                    Message = $"Order #{order.OrderId} is now: {to.Label()}.",
                    CreatedAt = now,
                    ActionUrl = $"/CatererOrders?highlightOrderId={order.OrderId}"
                });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            if (refund != null)
            {
                await _provider.RefundAsync(order.PaymentId, refund.RefundId, refund.Amount);
            }

            return null;
        }
    }
}
