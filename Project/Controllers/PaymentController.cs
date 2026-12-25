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
        private readonly PaymentService _payments;
        private readonly DemoPay _provider;
        private readonly ILogService _logService;
        private readonly TimeProvider _clock;
        private readonly UiLanguage _ui;

        public PaymentController(
            VelsoirLeGoutContext context,
            ICartService cartService,
            CheckoutService checkoutService,
            PaymentService payments,
            DemoPay provider,
            ILogService logService,
            TimeProvider clock,
            UiLanguage ui)
        {
            _context = context;
            _cartService = cartService;
            _checkoutService = checkoutService;
            _payments = payments;
            _provider = provider;
            _logService = logService;
            _clock = clock;
            _ui = ui;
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

            var user = await _context.Users.SingleAsync(u => u.UserId == CurrentUserId);

            return await CheckoutViewAsync(cart, new EventDetailsViewModel
            {
                ContactName = user.FullName,
                ContactPhone = user.Phone
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(
            [Bind(Prefix = "Event")] EventDetailsViewModel details, decimal? expectedTotal)
        {
            if (!ModelState.IsValid)
            {
                if (!_ui.English) LocalizeEventErrors();
                var cart = await _cartService.GetCartAsync(CurrentUserId);
                return cart.CanCheckout ? await CheckoutViewAsync(cart, details) : RedirectToAction("Index", "Cart");
            }

            var result = await _checkoutService.PlaceOrdersAsync(CurrentUserId, details, expectedTotal);

            switch (result.Outcome)
            {
                case CheckoutOutcome.EmptyCart:
                case CheckoutOutcome.NotOrderable:
                    return RedirectToAction("Index", "Cart");

                case CheckoutOutcome.TotalChanged:
                    ModelState.AddModelError("", _ui.T("Fiyat değişti. Yeni toplamı kontrol edip tekrar onaylayın.",
                        "The price changed. Check the new total and confirm again."));
                    ModelState.Remove(nameof(expectedTotal));
                    return await CheckoutViewAsync(await _cartService.GetCartAsync(CurrentUserId), details);

                case CheckoutOutcome.NotAvailable:
                    ModelState.AddModelError("", _ui.T(result.Problem!.Turkish, result.Problem.English));
                    return await CheckoutViewAsync(await _cartService.GetCartAsync(CurrentUserId), details);

                case CheckoutOutcome.AlreadyPlaced:
                    return RedirectToAction("MyOrders", "Orders");
            }

            foreach (var order in result.Orders)
            {
                await _logService.LogAsync(
                    "OrderCreated",
                    $"Order #{order.OrderId} was created. Total: {order.TotalPrice:0.00} TL.",
                    order.UserId,
                    User.FindFirst(ClaimTypes.Email)?.Value);
            }

            return RedirectToAction("Pay", new { id = result.Orders[0].PaymentId });
        }

        private void LocalizeEventErrors()
        {
            foreach (var (key, field) in ModelState)
            {
                if (field?.Errors.Count is not > 0) continue;
                var message = key switch
                {
                    "Event.Date" => "Geçerli bir etkinlik tarihi seçin.",
                    "Event.Time" => "Geçerli bir başlangıç saati seçin.",
                    "Event.District" => "Ankara’da bir ilçe seçin.",
                    "Event.Address" => "Etkinliğin açık adresini girin (en fazla 300 karakter).",
                    "Event.ContactName" => "İletişim kurulacak kişinin adını ve soyadını girin (en fazla 150 karakter).",
                    "Event.ContactPhone" => "Geçerli bir telefon numarası girin. Örnek: 0500 000 00 00.",
                    "Event.Notes" => "Notunuzu 1.000 karakterle sınırlayın.",
                    _ => null
                };
                if (message == null) continue;
                field.Errors.Clear();
                field.Errors.Add(message);
            }
        }

        /// <summary>Sends the customer to the payment company's page.</summary>
        [HttpGet]
        public async Task<IActionResult> Pay(int id)
        {
            if (await FindPaymentAsync(id) is not { } payment)
            {
                return NotFound();
            }

            string result = Url.Action("Result", new { id })!;

            if (_payments.StateOf(payment) is PaymentState.Paid or PaymentState.TimeIsUp)
            {
                return LocalRedirect(result);
            }

            var session = _provider.Start(payment.PaymentId, payment.Amount, payment.ExpiresAt, result);
            return RedirectToAction("Pay", "DemoPay", new { id = session.Id });
        }

        /// <summary>Where the customer comes back to. Coming back proves nothing: only a notice marks orders as paid.</summary>
        [HttpGet]
        public async Task<IActionResult> Result(int id) =>
            await FindPaymentAsync(id) is { } payment ? View(payment) : NotFound();

        /// <summary>Lets the result page notice when the state changes.</summary>
        [HttpGet]
        public async Task<IActionResult> State(int id) =>
            await FindPaymentAsync(id) is { } payment ? Content(_payments.StateOf(payment).ToString()) : NotFound();

        private Task<Payment?> FindPaymentAsync(int id) =>
            _context.Payments
                .AsNoTracking()
                .Include(p => p.Notices)
                .Include(p => p.Orders)
                    .ThenInclude(o => o.CatererProfile)
                .Include(p => p.Orders)
                    .ThenInclude(o => o.Refund)
                .SingleOrDefaultAsync(p => p.PaymentId == id && p.Orders.Any(o => o.UserId == CurrentUserId));

        private async Task<IActionResult> CheckoutViewAsync(CartViewModel cart, EventDetailsViewModel details)
        {
            var catererIds = cart.Items.Select(i => i.CatererProfileId).ToList();
            int leadTimeDays = await _context.CatererProfiles
                .Where(c => catererIds.Contains(c.CatererProfileId))
                .MaxAsync(c => c.LeadTimeDays);
            DateOnly today = Istanbul.Today(_clock);

            return View("Checkout", new PaymentViewModel
            {
                Cart = cart,
                Event = details,
                EarliestDate = today.AddDays(leadTimeDays),
                LatestDate = today.AddDays(BookingRules.MaxDaysAhead)
            });
        }
    }
}
