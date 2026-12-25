using System.Text;
using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Project.Services
{
    /// <summary>Confirmation mail to the customer and to each caterer. A mail failure never undoes an order.</summary>
    public class OrderEmails
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogService _logService;
        private readonly ILogger<OrderEmails> _logger;

        public OrderEmails(
            VelsoirLeGoutContext context,
            IEmailService emailService,
            ILogService logService,
            ILogger<OrderEmails> logger)
        {
            _context = context;
            _emailService = emailService;
            _logService = logService;
            _logger = logger;
        }

        public async Task SendAsync(IReadOnlyCollection<int> orderIds)
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.CatererProfile)
                    .ThenInclude(c => c.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.OrderItemCustomizations)
                .Where(o => orderIds.Contains(o.OrderId))
                .ToListAsync();

            foreach (var order in orders)
            {
                await TrySendAsync(
                    order,
                    order.User,
                    $"Velsoir Le Goût Order Confirmation #{order.OrderId}",
                    Body(order, "Order Confirmation"));

                await TrySendAsync(
                    order,
                    order.CatererProfile.User,
                    $"New Velsoir Le Goût Order #{order.OrderId}",
                    Body(order, "New Order Notification"));
            }
        }

        /// <summary>Tells everyone except the one who acted that the order's status changed.</summary>
        public async Task SendStepAsync(int orderId, string actorRole)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.CatererProfile)
                    .ThenInclude(c => c.User)
                .Include(o => o.Refund)
                .Include(o => o.StatusChanges)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.OrderItemCustomizations)
                .SingleAsync(o => o.OrderId == orderId);

            string subject = $"Velsoir Le Goût Order #{order.OrderId}: {order.OrderStatus.Label()}";
            string body = Body(order, order.OrderStatus.Label());
            string? reason = order.StatusChanges.MaxBy(c => c.OrderStatusChangeId)?.Reason;

            if (reason != null)
            {
                body = $"Reason: {reason}{Environment.NewLine}{Environment.NewLine}{body}";
            }

            if (actorRole != "User")
            {
                await TrySendAsync(order, order.User, subject, body);
            }

            if (actorRole != "Caterer")
            {
                await TrySendAsync(order, order.CatererProfile.User, subject, body);
            }
        }

        private async Task TrySendAsync(Order order, User recipient, string subject, string body)
        {
            try
            {
                await _emailService.SendAsync(recipient.Email, subject, body);
                await _logService.LogAsync(
                    "EmailSent",
                    $"Email sent for order #{order.OrderId}.",
                    recipient.UserId,
                    recipient.Email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not send the email for order {OrderId}", order.OrderId);

                await _logService.LogAsync(
                    "EmailError",
                    $"Failed to send email for order #{order.OrderId}. Error: {ex.Message}",
                    recipient.UserId,
                    recipient.Email);
            }
        }

        private static string Body(Order order, string heading)
        {
            var builder = new StringBuilder();

            builder.AppendLine($"Velsoir Le Goût - {heading}");
            builder.AppendLine("====================================");
            builder.AppendLine($"Order ID: #{order.OrderId}");
            builder.AppendLine($"Caterer: {order.CatererProfile.BrandName}");
            builder.AppendLine($"Customer: {order.User.FullName}");
            builder.AppendLine($"Customer Email: {order.User.Email}");
            builder.AppendLine($"Order Time: {order.CreatedAt.ToIstanbul():dd.MM.yyyy HH:mm}");
            builder.AppendLine($"Event: {order.EventAt.ToIstanbul():dd.MM.yyyy HH:mm}");
            builder.AppendLine($"Event Address: {order.EventAddress}, {order.EventDistrict}");
            builder.AppendLine($"Contact: {order.ContactName}, {order.ContactPhone}");

            if (!string.IsNullOrWhiteSpace(order.EventNotes))
            {
                builder.AppendLine($"Notes: {order.EventNotes}");
            }

            builder.AppendLine($"Order Status: {order.OrderStatus.Label()}");
            builder.AppendLine($"Payment: {order.PaymentStatus.Label()} - {order.PaymentMethod}");

            if (order.Refund != null)
            {
                builder.AppendLine($"Refund: {order.Refund.Amount:0.00} TL");
            }

            builder.AppendLine($"Total: {order.TotalPrice:0.00} TL");
            builder.AppendLine("------------------------------------");

            foreach (var item in order.OrderItems)
            {
                builder.AppendLine($"Package: {item.MenuItemName}");
                builder.AppendLine($"Guests: {item.Quantity}");
                builder.AppendLine($"Subtotal: {item.Subtotal:0.00} TL");

                foreach (var option in item.OrderItemCustomizations)
                {
                    builder.AppendLine(
                        $"- {option.OptionName} | Guests: {option.Quantity} | Price Change: {option.PriceChange:0.00} TL");
                }

                builder.AppendLine("------------------------------------");
            }

            return builder.ToString();
        }
    }
}
