using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "User")]
    public class PaymentController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly ICartService _cartService;
        private readonly CheckoutService _checkoutService;
        private readonly OrderEmails _orderEmails;
        private readonly ILogService _logService;

        public PaymentController(
            VelsoirLeGoutContext context,
            ICartService cartService,
            CheckoutService checkoutService,
            OrderEmails orderEmails,
            ILogService logService)
        {
            _context = context;
            _cartService = cartService;
            _checkoutService = checkoutService;
            _orderEmails = orderEmails;
            _logService = logService;
        }

        private int CurrentUserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = await _cartService.GetCartAsync(CurrentUserId);

            if (!cart.CanCheckout)
            {
                return RedirectToAction("Index", "Cart");
            }

            return View(new PaymentViewModel { Cart = cart });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(decimal? expectedTotal)
        {
            var result = await _checkoutService.PlaceOrdersAsync(CurrentUserId, expectedTotal);

            switch (result.Outcome)
            {
                case CheckoutOutcome.EmptyCart:
                case CheckoutOutcome.NotOrderable:
                    return RedirectToAction("Index", "Cart");

                case CheckoutOutcome.TotalChanged:
                    ModelState.AddModelError("", "The price changed. Check the new total and confirm again.");
                    ModelState.Remove(nameof(expectedTotal));
                    return View(new PaymentViewModel { Cart = await _cartService.GetCartAsync(CurrentUserId) });

                case CheckoutOutcome.AlreadyPlaced:
                    return RedirectToAction("MyOrders", "Orders");
            }

            var orderIds = result.Orders.Select(o => o.OrderId).ToList();

            foreach (var order in result.Orders)
            {
                await _logService.LogAsync(
                    "OrderCreated",
                    $"Order #{order.OrderId} was created. Total: {order.TotalPrice:0.00} TL.",
                    order.UserId,
                    User.FindFirst(ClaimTypes.Email)?.Value);
            }

            await _orderEmails.SendAsync(orderIds);

            return RedirectToAction("Success", new { id = orderIds[0], also = orderIds.Skip(1) });
        }

        public async Task<IActionResult> Success(int id, [FromQuery] List<int>? also = null)
        {
            var ids = (also ?? []).Prepend(id).ToList();

            var orders = await _context.Orders
                .Include(o => o.CatererProfile)
                .Where(o => ids.Contains(o.OrderId) && o.UserId == CurrentUserId)
                .OrderBy(o => o.OrderId)
                .ToListAsync();

            if (orders.All(o => o.OrderId != id))
            {
                return NotFound();
            }

            return View(orders);
        }
    }
}
