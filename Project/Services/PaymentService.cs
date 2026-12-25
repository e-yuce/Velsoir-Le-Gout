using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Project.Services
{
    public enum PaymentState
    {
        Waiting,
        Failed,
        TimeIsUp,
        Paid
    }

    /// <summary>The one place that marks orders as paid, refunded or not paid in time.</summary>
    public class PaymentService
    {
        public const decimal CommissionRate = 0.10m;

        /// <summary>How long an unpaid order keeps its place on the caterer's day.</summary>
        public static readonly TimeSpan TimeToPay = TimeSpan.FromMinutes(30);

        /// <summary>What is left of a paid order after its refund.</summary>
        public static readonly Expression<Func<Order, decimal>> Kept =
            o => o.TotalPrice - (o.Refund == null ? 0 : o.Refund.Amount);

        /// <summary>Velsoir's share. Only for completed orders.</summary>
        public static readonly Expression<Func<Order, decimal>> Commission =
            o => Math.Round((o.TotalPrice - (o.Refund == null ? 0 : o.Refund.Amount)) * CommissionRate, 2);

        // A payment made in the last second still has to reach us.
        private static readonly TimeSpan Grace = TimeSpan.FromMinutes(2);

        private static readonly TimeSpan RefundPatience = TimeSpan.FromMinutes(5);

        private readonly VelsoirLeGoutContext _context;
        private readonly DemoPay _provider;
        private readonly OrderEmails _orderEmails;
        private readonly ILogService _logService;
        private readonly TimeProvider _clock;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(
            VelsoirLeGoutContext context,
            DemoPay provider,
            OrderEmails orderEmails,
            ILogService logService,
            TimeProvider clock,
            ILogger<PaymentService> logger)
        {
            _context = context;
            _provider = provider;
            _orderEmails = orderEmails;
            _logService = logService;
            _clock = clock;
            _logger = logger;
        }

        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        /// <param name="payment">Must include its notices.</param>
        public PaymentState StateOf(Payment payment)
        {
            if (payment.PaidAt != null)
            {
                return PaymentState.Paid;
            }

            if (payment.ExpiresAt <= Now)
            {
                return PaymentState.TimeIsUp;
            }

            // After a failure the customer may have paid on a second try, and that notice is still on its way.
            return payment.Notices.MaxBy(n => n.ReceivedAt)?.Type == Notice.PaymentFailed && !_provider.IsPaid(payment.PaymentId)
                ? PaymentState.Failed
                : PaymentState.Waiting;
        }

        /// <summary>Acts on a notice whose signature was already checked. Returns false when it cannot be right.</summary>
        public async Task<bool> HandleAsync(string noticeId, byte[] body)
        {
            if (Read(body) is not { Data: { Currency: DemoPay.Currency } data } notice)
            {
                return false;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            if (await LockAsync(data.PaymentId) is not { } payment)
            {
                return false;
            }

            if (await _context.PaymentNotices.AnyAsync(n => n.PaymentNoticeId == noticeId))
            {
                return true;
            }

            var newOrders = new List<Order>();

            switch (notice.Type)
            {
                case Notice.PaymentSucceeded when data.Amount == payment.Amount:
                    // A second payment notice with a new id changes nothing.
                    if (payment.PaidAt == null)
                    {
                        newOrders = MarkPaid(payment);
                    }

                    break;

                case Notice.PaymentFailed:
                    break;

                case Notice.RefundSucceeded when FindRefund(payment, data) is { } refund:
                    refund.CompletedAt ??= Now;
                    refund.Order.PaymentStatus = refund.Amount == refund.Order.TotalPrice
                        ? PaymentStatus.Refunded
                        : PaymentStatus.PartlyRefunded;
                    break;

                default:
                    _logger.LogError(
                        "Payment notice {NoticeId} does not match payment {PaymentId}", noticeId, payment.PaymentId);
                    return false;
            }

            _context.PaymentNotices.Add(new PaymentNotice
            {
                PaymentNoticeId = noticeId,
                PaymentId = payment.PaymentId,
                Type = notice.Type,
                ReceivedAt = Now
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await _logService.LogAsync(
                "PaymentNotice",
                $"Payment #{payment.PaymentId}: {notice.Type}, {data.Amount:0.00} TL.",
                payment.Orders.First().UserId);

            if (newOrders.Count > 0)
            {
                await _orderEmails.SendAsync(newOrders.Select(o => o.OrderId).ToList());
            }

            if (notice.Type == Notice.PaymentSucceeded)
            {
                foreach (var refund in payment.Orders.Select(o => o.Refund).OfType<Refund>().Where(r => r.CompletedAt == null))
                {
                    await _provider.RefundAsync(payment.PaymentId, refund.RefundId, refund.Amount);
                }
            }

            return true;
        }

        /// <summary>Cancels orders that were not paid in time, which gives their day back.</summary>
        public async Task CancelUnpaidAsync()
        {
            DateTime limit = Now - Grace;
            var lateIds = await _context.Payments
                .Where(p => p.PaidAt == null && p.ExpiresAt < limit &&
                    p.Orders.Any(o => o.OrderStatus == OrderStatus.AwaitingPayment))
                .Select(p => p.PaymentId)
                .ToListAsync();

            foreach (int paymentId in lateIds)
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                if (await LockAsync(paymentId) is not { PaidAt: null } payment)
                {
                    continue;
                }

                foreach (var order in payment.Orders.Where(o => o.OrderStatus == OrderStatus.AwaitingPayment))
                {
                    Move(order, OrderStatus.Cancelled, null, "Not paid in time");
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
        }

        /// <summary>Asks again for refunds that got no answer, for example because the site restarted.</summary>
        public async Task RepeatRefundsAsync()
        {
            DateTime limit = Now - RefundPatience;
            var waiting = await _context.Refunds
                .Where(r => r.CompletedAt == null && r.RequestedAt < limit)
                .Select(r => new { r.RefundId, r.Amount, r.Order.PaymentId })
                .ToListAsync();

            foreach (var refund in waiting)
            {
                await _provider.RefundAsync(refund.PaymentId, refund.RefundId, refund.Amount);
            }
        }

        private static Notice? Read(byte[] body)
        {
            try
            {
                return JsonSerializer.Deserialize<Notice>(body, JsonSerializerOptions.Web);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // The lock lasts until the transaction ends, so a notice and the time limit cannot both decide about one payment.
        // The orders are read after it, because a joined read could see them as they were before the wait.
        private async Task<Payment?> LockAsync(int paymentId)
        {
            var payment = await _context.Payments
                .FromSql($"SELECT * FROM Payments WITH (UPDLOCK) WHERE PaymentId = {paymentId}")
                .SingleOrDefaultAsync();

            if (payment != null)
            {
                await _context.Entry(payment).Collection(p => p.Orders).Query().Include(o => o.Refund).LoadAsync();
            }

            return payment;
        }

        private static Refund? FindRefund(Payment payment, NoticeData data) =>
            payment.Orders
                .Select(o => o.Refund)
                .SingleOrDefault(r => r != null && r.RefundId == data.RefundId && r.Amount == data.Amount);

        /// <returns>The orders that now go to their caterers.</returns>
        private List<Order> MarkPaid(Payment payment)
        {
            var newOrders = new List<Order>();
            DateTime now = Now;
            payment.PaidAt = now;

            foreach (var order in payment.Orders)
            {
                order.PaymentStatus = PaymentStatus.Paid;

                // Too late: the order was cancelled and someone else may have its place, so the money goes back.
                if (order.OrderStatus != OrderStatus.AwaitingPayment)
                {
                    order.Refund = new Refund { Amount = order.TotalPrice, RequestedAt = now };
                    continue;
                }

                Move(order, OrderStatus.AwaitingCaterer, order.UserId);
                newOrders.Add(order);

                _context.CatererNotifications.Add(new CatererNotification
                {
                    CatererProfileId = order.CatererProfileId,
                    OrderId = order.OrderId,
                    SenderUserId = order.UserId,
                    NotificationType = "OrderPlaced",
                    Title = "New order",
                    Message = $"You have a new order: #{order.OrderId}.",
                    CreatedAt = now,
                    ActionUrl = $"/CatererOrders?highlightOrderId={order.OrderId}"
                });
            }

            return newOrders;
        }

        private void Move(Order order, OrderStatus to, int? userId, string? reason = null)
        {
            _context.OrderStatusChanges.Add(new OrderStatusChange
            {
                OrderId = order.OrderId,
                FromStatus = order.OrderStatus,
                ToStatus = to,
                ChangedByUserId = userId,
                ChangedAt = Now,
                Reason = reason
            });

            order.OrderStatus = to;
        }
    }
}
