using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;

namespace Project.Controllers
{
    [Authorize]
    public class DocumentsController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IReceiptPdfService _receiptPdfService;
        private readonly IAgreementPdfService _agreementPdfService;
        private readonly ILogService _logService;

        public DocumentsController(
            VelsoirLeGoutContext context,
            IReceiptPdfService receiptPdfService,
            IAgreementPdfService agreementPdfService,
            ILogService logService)
        {
            _context = context;
            _receiptPdfService = receiptPdfService;
            _agreementPdfService = agreementPdfService;
            _logService = logService;
        }

        public async Task<IActionResult> Receipt(int orderId)
        {
            var order = LoadOrder(orderId);

            if (order == null)
            {
                return NotFound();
            }

            int? currentUserId = GetCurrentUserId();

            if (!IsAllowedToViewDocument(order, currentUserId))
            {
                return Forbid();
            }

            byte[] pdfBytes = _receiptPdfService.GenerateReceiptPdf(order);

            await _logService.LogAsync(
                "ReceiptGenerated",
                $"Receipt PDF generated for order #{order.OrderId}.",
                currentUserId,
                User.FindFirst(ClaimTypes.Email)?.Value
            );

            string fileName = $"Velsoir_Receipt_Order_{order.OrderId}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }

        public async Task<IActionResult> Agreement(int orderId)
        {
            var order = LoadOrder(orderId);

            if (order == null)
            {
                return NotFound();
            }

            int? currentUserId = GetCurrentUserId();

            if (!IsAllowedToViewDocument(order, currentUserId))
            {
                return Forbid();
            }

            byte[] pdfBytes = _agreementPdfService.GenerateAgreementPdf(order);

            await _logService.LogAsync(
                "AgreementGenerated",
                $"Agreement PDF generated for order #{order.OrderId}.",
                currentUserId,
                User.FindFirst(ClaimTypes.Email)?.Value
            );

            string fileName = $"Velsoir_Agreement_Order_{order.OrderId}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }

        // Before the payment there is nothing to confirm, and the caterer must not see the customer's details yet.
        private Order? LoadOrder(int orderId)
        {
            return _context.Orders
                .Include(o => o.User)
                .Include(o => o.CatererProfile)
                .Include(o => o.Payment)
                .Include(o => o.Refund)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.OrderItemCustomizations)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                        .ThenInclude(mi => mi.CatererProfile)
                            .ThenInclude(cp => cp.User)
                .FirstOrDefault(o => o.OrderId == orderId && o.PaymentStatus != PaymentStatus.Unpaid);
        }

        private bool IsAllowedToViewDocument(Order order, int? currentUserId)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            if (currentUserId == null)
            {
                return false;
            }

            if (User.IsInRole("User"))
            {
                return order.UserId == currentUserId.Value;
            }

            if (User.IsInRole("Caterer"))
            {
                return order.CatererProfile.UserId == currentUserId.Value;
            }

            return false;
        }

        private int? GetCurrentUserId()
        {
            string? userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userIdValue))
            {
                return null;
            }

            return int.Parse(userIdValue);
        }
    }
}