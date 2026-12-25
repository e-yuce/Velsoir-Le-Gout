using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;

namespace Project.Controllers
{
    [Authorize(Roles = "User,Caterer,Admin")]
    public class OrderStepsController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly OrderSteps _orderSteps;
        private readonly OrderEmails _orderEmails;
        private readonly ILogService _logService;

        public OrderStepsController(
            VelsoirLeGoutContext context,
            OrderSteps orderSteps,
            OrderEmails orderEmails,
            ILogService logService)
        {
            _context = context;
            _orderSteps = orderSteps;
            _orderEmails = orderEmails;
            _logService = logService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Move(int orderId, OrderStatus to, string? reason, decimal? partialRefund)
        {
            int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            string role = User.FindFirst(ClaimTypes.Role)!.Value;

            var order = await _context.Orders
                .AsNoTracking()
                .SingleOrDefaultAsync(o => o.OrderId == orderId &&
                    (role == "Admin" ||
                     (role == "User" && o.UserId == userId) ||
                     (role == "Caterer" && o.CatererProfile.UserId == userId)));

            if (order == null)
            {
                return NotFound();
            }

            // A refund that is not a number must not be taken for no refund.
            string? problem = ModelState.IsValid
                ? await _orderSteps.MoveAsync(order, to, role, userId, reason, partialRefund)
                : "Check what you entered and try again.";

            if (problem == null)
            {
                await _logService.LogAsync(
                    "OrderStatusChanged",
                    $"Order #{orderId} went from {order.OrderStatus} to {to}.",
                    userId,
                    User.FindFirst(ClaimTypes.Email)?.Value);
                await _orderEmails.SendStepAsync(orderId, role);

                TempData["SuccessMessage"] = $"Order #{orderId}: {to.Label()}.";
            }
            else
            {
                TempData["ErrorMessage"] = $"Order #{orderId}: {problem}";
            }

            return role switch
            {
                "Admin" => RedirectToAction("Orders", "Admin"),
                "Caterer" => RedirectToAction("Index", "CatererOrders", new { highlightOrderId = orderId }, $"order-{orderId}"),
                _ => RedirectToAction("MyOrders", "Orders")
            };
        }
    }
}
