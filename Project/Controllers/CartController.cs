using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;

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

        private int CurrentUserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        public async Task<IActionResult> Index()
        {
            return View(await _cartService.GetCartAsync(CurrentUserId));
        }

        [HttpGet]
        public IActionResult Add(int id)
        {
            return RedirectToAction("Details", "Menu", new { id });
        }

        // singleChoices holds the radio and drop-down picks, keyed by group so that groups stay independent.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(
            int menuItemId,
            int quantity,
            List<int>? selectedCustomizationOptionIds,
            Dictionary<int, int>? singleChoices,
            Dictionary<int, int>? optionQuantities)
        {
            var menuItem = await _context.MenuItems
                .AsNoTracking()
                .Include(m => m.CatererProfile)
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.CustomizationOptions)
                .FirstOrDefaultAsync(m => m.MenuItemId == menuItemId);

            if (menuItem == null || !PackagePricing.IsOrderable(menuItem))
            {
                return NotFound();
            }

            var selections = (optionQuantities ?? [])
                .Where(q => q.Value > 0)
                .ToDictionary(q => q.Key, q => q.Value);

            var picked = (selectedCustomizationOptionIds ?? [])
                .Concat((singleChoices ?? []).Values)
                .Where(id => id > 0);

            foreach (int optionId in picked)
            {
                selections.TryAdd(optionId, 0);
            }

            var item = PackagePricing.Price(menuItem, quantity, selections);

            if (item.Problem != null)
            {
                TempData["ErrorMessage"] = item.Problem;
                return RedirectToAction("Details", "Menu", new { id = menuItemId });
            }

            await _cartService.AddAsync(CurrentUserId, menuItemId, quantity, selections);

            TempData["SuccessMessage"] = "Catering package added to cart.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            await _cartService.RemoveAsync(CurrentUserId, cartItemId);

            TempData["SuccessMessage"] = "Package removed from cart.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            await _cartService.ClearAsync(CurrentUserId);

            TempData["SuccessMessage"] = "Cart cleared.";
            return RedirectToAction("Index");
        }
    }
}
