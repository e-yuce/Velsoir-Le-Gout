using System.Security.Claims;
using System.Text;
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
        private readonly IEmailService _emailService;
        private readonly ILogService _logService;

        public PaymentController(
            VelsoirLeGoutContext context,
            ICartService cartService,
            IEmailService emailService,
            ILogService logService)
        {
            _context = context;
            _cartService = cartService;
            _emailService = emailService;
            _logService = logService;
        }

        [HttpGet]
        public IActionResult Checkout()
        {
            var cart = BuildCartViewModel();

            if (cart.Items.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            var viewModel = new PaymentViewModel
            {
                Cart = cart
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(PaymentViewModel model)
        {
            var cart = BuildCartViewModel();
            model.Cart = cart;

            if (cart.Items.Count == 0)
            {
                ModelState.AddModelError("", "Your cart is empty.");
                return View(model);
            }

            ValidateCartBeforePayment(cart);

            string cleanedCardNumber = string.IsNullOrWhiteSpace(model.CardNumber)
                ? string.Empty
                : model.CardNumber.Replace(" ", "").Replace("-", "");

            if (string.IsNullOrWhiteSpace(model.CardHolderName))
            {
                ModelState.AddModelError("CardHolderName", "Card holder name is required.");
            }

            if (cleanedCardNumber.Length != 16 || !cleanedCardNumber.All(char.IsDigit))
            {
                ModelState.AddModelError("CardNumber", "Card number must contain exactly 16 digits.");
            }

            if (string.IsNullOrWhiteSpace(model.ExpiryDate))
            {
                ModelState.AddModelError("ExpiryDate", "Expiry date is required.");
            }

            if (string.IsNullOrWhiteSpace(model.Cvv) ||
                model.Cvv.Length < 3 ||
                model.Cvv.Length > 4 ||
                !model.Cvv.All(char.IsDigit))
            {
                ModelState.AddModelError("Cvv", "CVV must contain 3 or 4 digits.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int? userId = GetCurrentUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == userId.Value);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var order = new Order
            {
                UserId = user.UserId,
                TotalPrice = cart.TotalPrice,
                OrderStatus = "Completed",
                PaymentStatus = "Paid",
                PaymentMethod = "Simulated Card",
                CardLastFour = cleanedCardNumber.Substring(cleanedCardNumber.Length - 4),
                CreatedAt = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "OrderCreated",
                $"Order #{order.OrderId} was created. Total: {order.TotalPrice:0.00} TL.",
                user.UserId,
                user.Email
            );

            await _logService.LogAsync(
                "PaymentSimulated",
                $"Simulated payment completed for order #{order.OrderId}. Card last four: {order.CardLastFour}.",
                user.UserId,
                user.Email
            );

            foreach (var cartItem in cart.Items)
            {
                var orderItem = new OrderItem
                {
                    OrderId = order.OrderId,
                    MenuItemId = cartItem.MenuItemId,
                    MenuItemName = cartItem.MenuItemName,
                    Quantity = cartItem.Quantity,
                    UnitPrice = cartItem.UnitPrice,
                    CustomizationTotal = cartItem.CustomizationTotal,
                    Subtotal = cartItem.Subtotal
                };

                _context.OrderItems.Add(orderItem);
                await _context.SaveChangesAsync();

                foreach (var option in cartItem.SelectedOptionDetails)
                {
                    var orderCustomization = new OrderItemCustomization
                    {
                        OrderItemId = orderItem.OrderItemId,
                        CustomizationOptionId = option.CustomizationOptionId,
                        OptionName = option.OptionName,
                        PriceChange = option.PriceChange,
                        Quantity = option.Quantity
                    };

                    _context.OrderItemCustomizations.Add(orderCustomization);
                }

                await _context.SaveChangesAsync();
            }

            _cartService.ClearCart();

            var savedOrder = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.OrderItemCustomizations)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                        .ThenInclude(mi => mi.CatererProfile)
                            .ThenInclude(cp => cp.User)
                .FirstOrDefaultAsync(o => o.OrderId == order.OrderId);

            if (savedOrder != null)
            {
                await SendOrderEmailsAsync(savedOrder);
            }

            return RedirectToAction("Success", new { id = order.OrderId });
        }

        public IActionResult Success(int id)
        {
            var order = _context.Orders
                .FirstOrDefault(o => o.OrderId == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        private void ValidateCartBeforePayment(CartViewModel cart)
        {
            foreach (var item in cart.Items)
            {
                if (item.Quantity < item.MinimumOrderQuantity)
                {
                    ModelState.AddModelError(
                        "",
                        $"Minimum order for {item.MenuItemName} is {item.MinimumOrderQuantity} guests."
                    );
                }

                var menuItem = _context.MenuItems
                    .Include(m => m.CustomizationGroups)
                        .ThenInclude(g => g.CustomizationOptions)
                    .FirstOrDefault(m => m.MenuItemId == item.MenuItemId);

                if (menuItem == null)
                {
                    ModelState.AddModelError(
                        "",
                        $"Menu item could not be found for {item.MenuItemName}."
                    );

                    continue;
                }

                foreach (var group in menuItem.CustomizationGroups.OrderBy(g => g.DisplayOrder))
                {
                    bool isWholeGuestChoiceGroup = IsWholeGuestChoiceGroup(group.GroupName);

                    var groupOptionIds = group.CustomizationOptions
                        .Where(o => o.IsAvailable)
                        .Select(o => o.CustomizationOptionId)
                        .ToList();

                    var selectedForGroup = item.SelectedOptionDetails
                        .Where(o => groupOptionIds.Contains(o.CustomizationOptionId))
                        .ToList();

                    int selectedCount = selectedForGroup.Count;
                    int selectedQuantityTotal = selectedForGroup.Sum(o => o.Quantity);

                    if (group.IsRequired && selectedCount == 0)
                    {
                        ModelState.AddModelError(
                            "",
                            $"{group.GroupName} is required for {item.MenuItemName}."
                        );

                        continue;
                    }

                    if (!group.IsRequired && selectedCount == 0)
                    {
                        continue;
                    }

                    if (isWholeGuestChoiceGroup)
                    {
                        if (selectedCount < group.MinSelection)
                        {
                            ModelState.AddModelError(
                                "",
                                $"{group.GroupName} for {item.MenuItemName} requires at least {group.MinSelection} option(s)."
                            );
                        }

                        if (selectedCount > group.MaxSelection)
                        {
                            ModelState.AddModelError(
                                "",
                                $"{group.GroupName} for {item.MenuItemName} allows at most {group.MaxSelection} option(s)."
                            );
                        }

                        continue;
                    }

                    if (selectedCount < group.MinSelection)
                    {
                        ModelState.AddModelError(
                            "",
                            $"{group.GroupName} for {item.MenuItemName} requires at least {group.MinSelection} option(s)."
                        );
                    }

                    if (selectedCount > group.MaxSelection)
                    {
                        ModelState.AddModelError(
                            "",
                            $"{group.GroupName} for {item.MenuItemName} allows at most {group.MaxSelection} option(s)."
                        );
                    }

                    if (selectedQuantityTotal != item.Quantity)
                    {
                        ModelState.AddModelError(
                            "",
                            $"{group.GroupName} split for {item.MenuItemName} must equal {item.Quantity} guests. Current total is {selectedQuantityTotal}."
                        );
                    }
                }
            }
        }

        private CartViewModel BuildCartViewModel()
        {
            var cookieItems = _cartService.GetCartItems();
            var cart = new CartViewModel();

            foreach (var cookieItem in cookieItems)
            {
                var menuItem = _context.MenuItems
                    .Include(m => m.CatererProfile)
                    .FirstOrDefault(m => m.MenuItemId == cookieItem.MenuItemId);

                if (menuItem == null)
                {
                    continue;
                }

                int minimumQuantity = menuItem.MinimumOrderQuantity;

                int safeQuantity = cookieItem.Quantity < minimumQuantity
                    ? minimumQuantity
                    : cookieItem.Quantity;

                if (cookieItem.Quantity < minimumQuantity)
                {
                    _cartService.UpdateQuantity(cookieItem.CartItemId, minimumQuantity);
                }

                var selectedOptions = _context.CustomizationOptions
                    .Include(o => o.CustomizationGroup)
                    .Where(o => cookieItem.SelectedCustomizationOptionIds.Contains(o.CustomizationOptionId))
                    .ToList();

                var selectedOptionDetails = selectedOptions
                    .Select(option =>
                    {
                        bool isWholeGuestChoiceGroup = IsWholeGuestChoiceGroup(option.CustomizationGroup.GroupName);

                        int optionQuantity;

                        if (isWholeGuestChoiceGroup)
                        {
                            optionQuantity = safeQuantity;
                        }
                        else
                        {
                            bool hasSpecificQuantity = cookieItem.CustomizationOptionQuantities
                                .TryGetValue(option.CustomizationOptionId, out int storedQuantity);

                            optionQuantity = hasSpecificQuantity
                                ? storedQuantity
                                : safeQuantity;
                        }

                        if (optionQuantity < 0)
                        {
                            optionQuantity = 0;
                        }

                        return new CartSelectedOptionViewModel
                        {
                            CustomizationGroupId = option.CustomizationGroupId,
                            CustomizationOptionId = option.CustomizationOptionId,
                            GroupName = option.CustomizationGroup.GroupName,
                            OptionName = option.OptionName,
                            PriceChange = option.PriceChange,
                            Quantity = optionQuantity,
                            LineTotal = option.PriceChange * optionQuantity
                        };
                    })
                    .OrderBy(o => o.GroupName)
                    .ThenBy(o => o.OptionName)
                    .ToList();

                decimal baseTotal = menuItem.BasePrice * safeQuantity;
                decimal customizationTotal = selectedOptionDetails.Sum(o => o.LineTotal);
                decimal subtotal = baseTotal + customizationTotal;
                decimal unitPrice = safeQuantity > 0
                    ? subtotal / safeQuantity
                    : menuItem.BasePrice;

                cart.Items.Add(new CartItemViewModel
                {
                    CartItemId = cookieItem.CartItemId,
                    MenuItemId = menuItem.MenuItemId,
                    MenuItemName = menuItem.Name,
                    Description = menuItem.Description,
                    ImagePath = string.IsNullOrWhiteSpace(menuItem.ImagePath)
                        ? "/theme/assets/images/listing-01.jpg"
                        : menuItem.ImagePath,
                    CatererName = menuItem.CatererProfile?.BrandName ?? "Catering Partner",
                    Quantity = safeQuantity,
                    MinimumOrderQuantity = minimumQuantity,
                    BasePrice = menuItem.BasePrice,
                    BaseTotal = baseTotal,
                    CustomizationTotal = customizationTotal,
                    UnitPrice = unitPrice,
                    Subtotal = subtotal,
                    SelectedOptions = selectedOptions,
                    SelectedOptionDetails = selectedOptionDetails
                });
            }

            cart.TotalPrice = cart.Items.Sum(i => i.Subtotal);

            return cart;
        }

        private async Task SendOrderEmailsAsync(Order order)
        {
            if (order.User == null)
            {
                return;
            }

            string userEmailBody = BuildUserOrderEmail(order);

            try
            {
                await _emailService.SendAsync(
                    order.User.Email,
                    $"Velsoir Le Goût Order Confirmation #{order.OrderId}",
                    userEmailBody
                );

                await _logService.LogAsync(
                    "EmailSent",
                    $"Order confirmation email sent to user for order #{order.OrderId}.",
                    order.UserId,
                    order.User.Email
                );
            }
            catch (Exception ex)
            {
                await _logService.LogAsync(
                    "EmailError",
                    $"Failed to send user email for order #{order.OrderId}. Error: {ex.Message}",
                    order.UserId,
                    order.User.Email
                );
            }

            var catererGroups = order.OrderItems
                .Where(oi =>
                    oi.MenuItem != null &&
                    oi.MenuItem.CatererProfile != null &&
                    oi.MenuItem.CatererProfile.User != null)
                .GroupBy(oi => oi.MenuItem!.CatererProfile);

            foreach (var catererGroup in catererGroups)
            {
                var caterer = catererGroup.Key;
                var catererUser = caterer.User;

                if (catererUser == null)
                {
                    continue;
                }

                string catererEmailBody = BuildCatererOrderEmail(
                    order,
                    caterer,
                    catererGroup.ToList()
                );

                try
                {
                    await _emailService.SendAsync(
                        catererUser.Email,
                        $"New Velsoir Le Goût Order #{order.OrderId}",
                        catererEmailBody
                    );

                    await _logService.LogAsync(
                        "EmailSent",
                        $"Order notification email sent to caterer {caterer.BrandName} for order #{order.OrderId}.",
                        catererUser.UserId,
                        catererUser.Email
                    );
                }
                catch (Exception ex)
                {
                    await _logService.LogAsync(
                        "EmailError",
                        $"Failed to send caterer email for order #{order.OrderId}. Error: {ex.Message}",
                        catererUser.UserId,
                        catererUser.Email
                    );
                }
            }
        }

        private string BuildUserOrderEmail(Order order)
        {
            var builder = new StringBuilder();

            builder.AppendLine("Velsoir Le Goût - Order Confirmation");
            builder.AppendLine("====================================");
            builder.AppendLine();
            builder.AppendLine($"Order ID: #{order.OrderId}");
            builder.AppendLine($"Customer: {order.User?.FullName}");
            builder.AppendLine($"Customer Email: {order.User?.Email}");
            builder.AppendLine($"Purchase Time: {order.CreatedAt:dd.MM.yyyy HH:mm}");
            builder.AppendLine($"Order Status: {order.OrderStatus}");
            builder.AppendLine($"Payment Status: {order.PaymentStatus}");
            builder.AppendLine($"Payment Method: {order.PaymentMethod}");
            builder.AppendLine($"Card Last Four: **** **** **** {order.CardLastFour}");
            builder.AppendLine($"Total Price: {order.TotalPrice:0.00} TL");
            builder.AppendLine();
            builder.AppendLine("Ordered Catering Packages:");
            builder.AppendLine("------------------------------------");

            foreach (var item in order.OrderItems)
            {
                string catererName = item.MenuItem?.CatererProfile?.BrandName ?? "Unknown Caterer";

                builder.AppendLine($"Package: {item.MenuItemName}");
                builder.AppendLine($"Caterer: {catererName}");
                builder.AppendLine($"Total Guest Count: {item.Quantity}");
                builder.AppendLine($"Average Price Per Guest: {item.UnitPrice:0.00} TL");
                builder.AppendLine($"Customization Total: {item.CustomizationTotal:0.00} TL");
                builder.AppendLine($"Subtotal: {item.Subtotal:0.00} TL");

                if (item.OrderItemCustomizations.Count > 0)
                {
                    builder.AppendLine("Selected Options:");

                    foreach (var customization in item.OrderItemCustomizations)
                    {
                        builder.AppendLine(
                            $"- {customization.OptionName} | Guests: {customization.Quantity} | Price Change: {customization.PriceChange:0.00} TL"
                        );
                    }
                }
                else
                {
                    builder.AppendLine("Selected Options: None");
                }

                builder.AppendLine("------------------------------------");
            }

            builder.AppendLine();
            builder.AppendLine("Thank you for using Velsoir Le Goût.");

            return builder.ToString();
        }

        private string BuildCatererOrderEmail(Order order, CatererProfile caterer, List<OrderItem> items)
        {
            var builder = new StringBuilder();

            builder.AppendLine("Velsoir Le Goût - New Order Notification");
            builder.AppendLine("========================================");
            builder.AppendLine();
            builder.AppendLine($"Order ID: #{order.OrderId}");
            builder.AppendLine($"Caterer: {caterer.BrandName}");
            builder.AppendLine($"Customer: {order.User?.FullName}");
            builder.AppendLine($"Customer Email: {order.User?.Email}");
            builder.AppendLine($"Purchase Time: {order.CreatedAt:dd.MM.yyyy HH:mm}");
            builder.AppendLine($"Order Status: {order.OrderStatus}");
            builder.AppendLine($"Payment Status: {order.PaymentStatus}");
            builder.AppendLine();

            decimal catererTotal = items.Sum(i => i.Subtotal);

            builder.AppendLine("Packages Ordered From Your Catering Company:");
            builder.AppendLine("------------------------------------");

            foreach (var item in items)
            {
                builder.AppendLine($"Package: {item.MenuItemName}");
                builder.AppendLine($"Total Guest Count: {item.Quantity}");
                builder.AppendLine($"Average Price Per Guest: {item.UnitPrice:0.00} TL");
                builder.AppendLine($"Customization Total: {item.CustomizationTotal:0.00} TL");
                builder.AppendLine($"Subtotal: {item.Subtotal:0.00} TL");

                if (item.OrderItemCustomizations.Count > 0)
                {
                    builder.AppendLine("Selected Options:");

                    foreach (var customization in item.OrderItemCustomizations)
                    {
                        builder.AppendLine(
                            $"- {customization.OptionName} | Guests: {customization.Quantity} | Price Change: {customization.PriceChange:0.00} TL"
                        );
                    }
                }
                else
                {
                    builder.AppendLine("Selected Options: None");
                }

                builder.AppendLine("------------------------------------");
            }

            builder.AppendLine($"Caterer Subtotal: {catererTotal:0.00} TL");
            builder.AppendLine();
            builder.AppendLine("Please prepare the order according to the selected guest counts and customization options.");

            return builder.ToString();
        }

        private int? GetCurrentUserId()
        {
            string? userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (int.TryParse(userIdValue, out int userId))
            {
                return userId;
            }

            return null;
        }

        private static bool IsSingleEventLevelChoiceGroup(string groupName)
        {
            return groupName.Contains("Service", StringComparison.OrdinalIgnoreCase) ||
                   groupName.Contains("Drink", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsWholeGuestMultiChoiceGroup(string groupName)
        {
            return groupName.Contains("Side", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsWholeGuestChoiceGroup(string groupName)
        {
            return IsSingleEventLevelChoiceGroup(groupName) ||
                   IsWholeGuestMultiChoiceGroup(groupName);
        }
    }
}