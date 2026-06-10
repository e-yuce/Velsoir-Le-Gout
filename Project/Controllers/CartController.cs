using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "User")]
    public class CartController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly ICartService _cartService;

        public CartController(VelsoirLeGoutContext context, ICartService cartService)
        {
            _context = context;
            _cartService = cartService;
        }

        public IActionResult Index()
        {
            var cart = BuildCartViewModel();
            return View(cart);
        }

        [HttpGet]
        public IActionResult Add(int id)
        {
            return RedirectToAction("Details", "Menu", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add(
            int menuItemId,
            int quantity,
            List<int>? selectedCustomizationOptionIds,
            Dictionary<int, int>? optionQuantities)
        {
            var menuItem = _context.MenuItems
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.CustomizationOptions)
                .FirstOrDefault(m => m.MenuItemId == menuItemId && m.IsAvailable == true);

            if (menuItem == null)
            {
                return NotFound();
            }

            int minimumQuantity = menuItem.MinimumOrderQuantity;

            if (quantity < minimumQuantity)
            {
                TempData["ErrorMessage"] = $"Minimum guest count for this package is {minimumQuantity}.";
                return RedirectToAction("Details", "Menu", new { id = menuItemId });
            }

            selectedCustomizationOptionIds ??= new List<int>();
            optionQuantities ??= new Dictionary<int, int>();

            optionQuantities = optionQuantities
                .Where(q => q.Key > 0 && q.Value > 0)
                .ToDictionary(q => q.Key, q => q.Value);

            foreach (var optionId in optionQuantities.Keys)
            {
                if (!selectedCustomizationOptionIds.Contains(optionId))
                {
                    selectedCustomizationOptionIds.Add(optionId);
                }
            }

            selectedCustomizationOptionIds = selectedCustomizationOptionIds
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            var availableOptionIds = menuItem.CustomizationGroups
                .SelectMany(g => g.CustomizationOptions)
                .Where(o => o.IsAvailable)
                .Select(o => o.CustomizationOptionId)
                .ToList();

            bool hasInvalidSelectedOption = selectedCustomizationOptionIds
                .Any(id => !availableOptionIds.Contains(id));

            bool hasInvalidQuantityOption = optionQuantities.Keys
                .Any(id => !availableOptionIds.Contains(id));

            if (hasInvalidSelectedOption || hasInvalidQuantityOption)
            {
                TempData["ErrorMessage"] = "Invalid customization option selected.";
                return RedirectToAction("Details", "Menu", new { id = menuItemId });
            }

            foreach (var group in menuItem.CustomizationGroups.OrderBy(g => g.DisplayOrder))
            {
                bool isWholeGuestChoiceGroup = IsWholeGuestChoiceGroup(group.GroupName);

                var availableGroupOptionIds = group.CustomizationOptions
                    .Where(o => o.IsAvailable)
                    .Select(o => o.CustomizationOptionId)
                    .ToList();

                if (isWholeGuestChoiceGroup)
                {
                    int selectedGroupCount = selectedCustomizationOptionIds
                        .Count(id => availableGroupOptionIds.Contains(id));

                    if (group.IsRequired && selectedGroupCount == 0)
                    {
                        TempData["ErrorMessage"] = $"Please select an option for {group.GroupName}.";
                        return RedirectToAction("Details", "Menu", new { id = menuItemId });
                    }

                    if (!group.IsRequired && selectedGroupCount == 0)
                    {
                        foreach (var optionId in availableGroupOptionIds)
                        {
                            optionQuantities.Remove(optionId);
                        }

                        continue;
                    }

                    if (selectedGroupCount < group.MinSelection)
                    {
                        TempData["ErrorMessage"] = $"Please select at least {group.MinSelection} option(s) for {group.GroupName}.";
                        return RedirectToAction("Details", "Menu", new { id = menuItemId });
                    }

                    if (selectedGroupCount > group.MaxSelection)
                    {
                        TempData["ErrorMessage"] = $"Please select at most {group.MaxSelection} option(s) for {group.GroupName}.";
                        return RedirectToAction("Details", "Menu", new { id = menuItemId });
                    }

                    foreach (var optionId in availableGroupOptionIds)
                    {
                        optionQuantities.Remove(optionId);
                    }

                    continue;
                }

                var selectedGroupQuantities = optionQuantities
                    .Where(q => availableGroupOptionIds.Contains(q.Key))
                    .ToDictionary(q => q.Key, q => q.Value);

                int selectedCount = selectedGroupQuantities.Count;
                int groupQuantityTotal = selectedGroupQuantities.Sum(q => q.Value);

                if (group.IsRequired && selectedCount == 0)
                {
                    TempData["ErrorMessage"] = $"Please select at least one option for {group.GroupName}.";
                    return RedirectToAction("Details", "Menu", new { id = menuItemId });
                }

                if (!group.IsRequired && selectedCount == 0)
                {
                    continue;
                }

                if (selectedCount < group.MinSelection)
                {
                    TempData["ErrorMessage"] = $"Please select at least {group.MinSelection} option(s) for {group.GroupName}.";
                    return RedirectToAction("Details", "Menu", new { id = menuItemId });
                }

                if (selectedCount > group.MaxSelection)
                {
                    TempData["ErrorMessage"] = $"Please select at most {group.MaxSelection} option(s) for {group.GroupName}.";
                    return RedirectToAction("Details", "Menu", new { id = menuItemId });
                }

                if (groupQuantityTotal != quantity)
                {
                    TempData["ErrorMessage"] =
                        $"{group.GroupName} quantities must equal the total guest count. Total guests: {quantity}, selected portions: {groupQuantityTotal}.";

                    return RedirectToAction("Details", "Menu", new { id = menuItemId });
                }
            }

            var cartItem = new CartCookieItem
            {
                CartItemId = Guid.NewGuid().ToString(),
                MenuItemId = menuItemId,
                Quantity = quantity,
                SelectedCustomizationOptionIds = selectedCustomizationOptionIds.Distinct().ToList(),
                CustomizationOptionQuantities = optionQuantities
            };

            _cartService.AddToCart(cartItem);

            TempData["SuccessMessage"] = "Catering package added to cart.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateQuantity(string cartItemId, int quantity)
        {
            var cartItems = _cartService.GetCartItems();
            var cartItem = cartItems.FirstOrDefault(i => i.CartItemId == cartItemId);

            if (cartItem == null)
            {
                TempData["ErrorMessage"] = "Cart item could not be found.";
                return RedirectToAction("Index");
            }

            if (cartItem.CustomizationOptionQuantities.Count > 0 && quantity != cartItem.Quantity)
            {
                TempData["ErrorMessage"] = "Guest count cannot be changed after option quantities are split. Remove the package and add it again with the new guest count.";
                return RedirectToAction("Index");
            }

            var menuItem = _context.MenuItems
                .FirstOrDefault(m => m.MenuItemId == cartItem.MenuItemId);

            if (menuItem == null)
            {
                TempData["ErrorMessage"] = "Menu item could not be found.";
                return RedirectToAction("Index");
            }

            int minimumQuantity = menuItem.MinimumOrderQuantity;

            if (quantity < minimumQuantity)
            {
                quantity = minimumQuantity;
                TempData["ErrorMessage"] = $"Minimum guest count for {menuItem.Name} is {minimumQuantity}.";
            }
            else
            {
                TempData["SuccessMessage"] = "Guest count updated.";
            }

            _cartService.UpdateQuantity(cartItemId, quantity);

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(string cartItemId)
        {
            _cartService.RemoveFromCart(cartItemId);

            TempData["SuccessMessage"] = "Package removed from cart.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            _cartService.ClearCart();

            TempData["SuccessMessage"] = "Cart cleared.";
            return RedirectToAction("Index");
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