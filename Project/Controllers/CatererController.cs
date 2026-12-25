using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "Caterer")]
    public class CatererController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IWebHostEnvironment _environment;

        public CatererController(VelsoirLeGoutContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public IActionResult Dashboard()
        {
            var catererProfile = GetCurrentCatererProfile();

            if (catererProfile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.IsApproved = catererProfile.IsApproved;

            ViewBag.TotalMenus = _context.MenuItems
                .Count(m => m.CatererProfileId == catererProfile.CatererProfileId);

            ViewBag.AvailableMenus = _context.MenuItems
                .Count(m => m.CatererProfileId == catererProfile.CatererProfileId && m.IsAvailable == true);

            ViewBag.AverageCatererRating = _context.Ratings
                .Where(r => r.CatererProfileId == catererProfile.CatererProfileId)
                .Select(r => (decimal?)r.CatererRating)
                .Average();

            ViewBag.RatingCount = _context.Ratings
                .Count(r => r.CatererProfileId == catererProfile.CatererProfileId);

            ViewBag.TotalReceivedOrders = _context.Orders
                .Count(o => o.CatererProfileId == catererProfile.CatererProfileId && o.Payment.PaidAt != null);

            ViewBag.TotalRevenue = _context.Orders
                .Where(o => o.CatererProfileId == catererProfile.CatererProfileId && o.Payment.PaidAt != null)
                .Sum(PaymentService.Kept);

            ViewBag.Commission = _context.Orders
                .Where(o => o.CatererProfileId == catererProfile.CatererProfileId && o.OrderStatus == OrderStatus.Completed)
                .Sum(PaymentService.Commission);

            return View();
        }

        public IActionResult MyMenus(string? searchTerm, string availabilityFilter = "All", int page = 1)
        {
            var catererProfile = GetCurrentCatererProfile();

            if (catererProfile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int pageSize = 8;

            var query = _context.MenuItems
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.CustomizationOptions)
                .Where(m => m.CatererProfileId == catererProfile.CatererProfileId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string trimmedSearch = searchTerm.Trim();
                var translatedNames = MenuPresentation.MatchingNames(trimmedSearch);

                query = query.Where(m =>
                    m.Name.Contains(trimmedSearch) || translatedNames.Contains(m.Name) ||
                    (m.Description != null && m.Description.Contains(trimmedSearch)));
            }

            if (availabilityFilter == "Available")
            {
                query = query.Where(m => m.IsAvailable == true);
            }
            else if (availabilityFilter == "Disabled")
            {
                query = query.Where(m => m.IsAvailable == false);
            }

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            if (page < 1)
            {
                page = 1;
            }

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var menus = query
                .OrderByDescending(m => m.MenuItemId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new CatererMenusIndexViewModel
            {
                SearchTerm = searchTerm,
                AvailabilityFilter = availabilityFilter,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalItems = totalItems,
                PageSize = pageSize,
                MenuItems = menus
            };

            return View(viewModel);
        }

        [HttpGet]
        public IActionResult CreateMenu()
        {
            return View(new CatererMenuFormViewModel
            {
                MinimumOrderQuantity = 15,
                IsAvailable = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMenu(CatererMenuFormViewModel model)
        {
            var photo = await CheckPhotoAsync(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var catererProfile = GetCurrentCatererProfile();

            if (catererProfile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            string imagePath = photo != null
                ? await ImageUploads.SaveAsync(photo, _environment.WebRootPath, "menu")
                : GetCatererProfileImageOrDefault(catererProfile);

            var menuItem = new MenuItem
            {
                CatererProfileId = catererProfile.CatererProfileId,
                Name = model.Name.Trim(),
                Description = model.Description.Trim(),
                BasePrice = model.BasePrice,
                MinimumOrderQuantity = model.MinimumOrderQuantity,
                ImagePath = imagePath,
                IsAvailable = model.IsAvailable,
                CreatedAt = DateTime.UtcNow
            };

            _context.MenuItems.Add(menuItem);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Package created. Now define its starter, main course, side, dessert, drink, and service options.";
            return RedirectToAction("ManageCustomizations", new { id = menuItem.MenuItemId });
        }

        [HttpGet]
        public IActionResult EditMenu(int id)
        {
            var menuItem = GetOwnedMenuItem(id);

            if (menuItem == null)
            {
                return NotFound();
            }

            var viewModel = new CatererMenuFormViewModel
            {
                MenuItemId = menuItem.MenuItemId,
                Name = menuItem.Name,
                Description = menuItem.Description ?? string.Empty,
                BasePrice = menuItem.BasePrice,
                MinimumOrderQuantity = menuItem.MinimumOrderQuantity,
                IsAvailable = menuItem.IsAvailable,
                ExistingImagePath = menuItem.ImagePath
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMenu(CatererMenuFormViewModel model)
        {
            if (model.MenuItemId == null)
            {
                return NotFound();
            }

            var menuItem = GetOwnedMenuItem(model.MenuItemId.Value);

            if (menuItem == null)
            {
                return NotFound();
            }

            var photo = await CheckPhotoAsync(model);

            if (!ModelState.IsValid)
            {
                model.ExistingImagePath = menuItem.ImagePath;
                return View(model);
            }

            menuItem.Name = model.Name.Trim();
            menuItem.Description = model.Description.Trim();
            menuItem.BasePrice = model.BasePrice;
            menuItem.MinimumOrderQuantity = model.MinimumOrderQuantity;
            menuItem.IsAvailable = model.IsAvailable;
            menuItem.UpdatedAt = DateTime.UtcNow;

            if (photo != null)
            {
                menuItem.ImagePath = await ImageUploads.SaveAsync(photo, _environment.WebRootPath, "menu");
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Package updated.";
            return RedirectToAction("MyMenus");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMenu(int id)
        {
            var menuItem = GetOwnedMenuItem(id);

            if (menuItem == null)
            {
                return NotFound();
            }

            menuItem.IsAvailable = false;
            menuItem.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Package disabled. Existing orders remain safe.";
            return RedirectToAction("MyMenus");
        }

        [HttpGet]
        public IActionResult ManageCustomizations(int id)
        {
            var menuItem = _context.MenuItems
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.CustomizationOptions)
                .FirstOrDefault(m => m.MenuItemId == id);

            if (menuItem == null || !IsOwnedByCurrentCaterer(menuItem))
            {
                return NotFound();
            }

            var viewModel = new CustomizationManagementViewModel
            {
                MenuItemId = menuItem.MenuItemId,
                MenuItemName = menuItem.Name,
                CustomizationGroups = menuItem.CustomizationGroups
                    .OrderBy(g => g.DisplayOrder)
                    .ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCustomizationGroup(
            int menuItemId,
            string groupName,
            string selectionType,
            bool isRequired,
            int minSelection,
            int maxSelection,
            bool appliesToAllGuests)
        {
            var menuItem = GetOwnedMenuItem(menuItemId);

            if (menuItem == null)
            {
                return NotFound();
            }

            if (MenuRules.CheckGroupName(groupName) is { } groupProblem)
            {
                TempData["ErrorMessage"] = groupProblem;
                return RedirectToAction("ManageCustomizations", new { id = menuItemId });
            }

            int currentMaxOrder = _context.CustomizationGroups
                .Where(g => g.MenuItemId == menuItemId)
                .Select(g => (int?)g.DisplayOrder)
                .Max() ?? 0;

            var group = MenuRules.NewGroup(
                menuItemId, groupName, selectionType, isRequired,
                minSelection, maxSelection, appliesToAllGuests, currentMaxOrder + 1);

            _context.CustomizationGroups.Add(group);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Customization group added.";
            return RedirectToAction("ManageCustomizations", new { id = menuItemId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCustomizationOption(
            int menuItemId,
            int customizationGroupId,
            string optionName,
            decimal priceChange,
            bool isDefault,
            bool isAvailable,
            List<Allergen>? allergens,
            bool allergensConfirmed)
        {
            var group = _context.CustomizationGroups
                .Include(g => g.MenuItem)
                .FirstOrDefault(g => g.CustomizationGroupId == customizationGroupId);

            if (group == null || group.MenuItemId != menuItemId || !IsOwnedByCurrentCaterer(group.MenuItem))
            {
                return NotFound();
            }

            if ((MenuRules.CheckOption(optionName, priceChange) ??
                 MenuRules.CheckAllergens(allergens, allergensConfirmed, ModelState.IsValid)) is { } optionProblem)
            {
                TempData["ErrorMessage"] = optionProblem;
                return RedirectToAction("ManageCustomizations", new { id = menuItemId });
            }

            int currentMaxOrder = _context.CustomizationOptions
                .Where(o => o.CustomizationGroupId == customizationGroupId)
                .Select(o => (int?)o.DisplayOrder)
                .Max() ?? 0;

            var option = new CustomizationOption
            {
                CustomizationGroupId = customizationGroupId,
                OptionName = optionName.Trim(),
                PriceChange = priceChange,
                IsDefault = isDefault,
                IsAvailable = isAvailable,
                DisplayOrder = currentMaxOrder + 1,
                Allergens = MenuRules.ConfirmedAllergens(allergens, allergensConfirmed)
            };

            _context.CustomizationOptions.Add(option);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Customization option added.";
            return RedirectToAction("ManageCustomizations", new { id = menuItemId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCustomizationOption(
            int menuItemId,
            int optionId,
            string optionName,
            decimal priceChange,
            bool isDefault,
            bool isAvailable,
            List<Allergen>? allergens,
            bool allergensConfirmed)
        {
            var option = _context.CustomizationOptions
                .Include(o => o.CustomizationGroup)
                    .ThenInclude(g => g.MenuItem)
                .FirstOrDefault(o => o.CustomizationOptionId == optionId);

            if (option == null || option.CustomizationGroup.MenuItemId != menuItemId || !IsOwnedByCurrentCaterer(option.CustomizationGroup.MenuItem))
            {
                return NotFound();
            }

            if ((MenuRules.CheckOption(optionName, priceChange) ??
                 MenuRules.CheckAllergens(allergens, allergensConfirmed, ModelState.IsValid)) is { } optionProblem)
            {
                TempData["ErrorMessage"] = optionProblem;
                return RedirectToAction("ManageCustomizations", new { id = menuItemId });
            }

            option.OptionName = optionName.Trim();
            option.PriceChange = priceChange;
            option.IsDefault = isDefault;
            option.IsAvailable = isAvailable;
            option.Allergens = MenuRules.ConfirmedAllergens(allergens, allergensConfirmed);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Customization option saved.";
            return RedirectToAction("ManageCustomizations", new { id = menuItemId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustomizationOption(int menuItemId, int optionId)
        {
            var option = _context.CustomizationOptions
                .Include(o => o.CustomizationGroup)
                    .ThenInclude(g => g.MenuItem)
                .FirstOrDefault(o => o.CustomizationOptionId == optionId);

            if (option == null || option.CustomizationGroup.MenuItemId != menuItemId || !IsOwnedByCurrentCaterer(option.CustomizationGroup.MenuItem))
            {
                return NotFound();
            }

            var oldOrderSelections = _context.OrderItemCustomizations
                .Where(oic => oic.CustomizationOptionId.HasValue &&
                              oic.CustomizationOptionId.Value == option.CustomizationOptionId)
                .ToList();

            foreach (var selection in oldOrderSelections)
            {
                selection.CustomizationOptionId = null;
            }

            _context.CustomizationOptions.Remove(option);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Customization option deleted. Existing order records remain safe.";
            return RedirectToAction("ManageCustomizations", new { id = menuItemId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustomizationGroup(int menuItemId, int groupId)
        {
            var group = _context.CustomizationGroups
                .Include(g => g.MenuItem)
                .Include(g => g.CustomizationOptions)
                .FirstOrDefault(g => g.CustomizationGroupId == groupId && g.MenuItemId == menuItemId);

            if (group == null || !IsOwnedByCurrentCaterer(group.MenuItem))
            {
                return NotFound();
            }

            var optionIds = group.CustomizationOptions
                .Select(o => o.CustomizationOptionId)
                .ToList();

            var oldOrderSelections = _context.OrderItemCustomizations
                .Where(oic => oic.CustomizationOptionId.HasValue &&
                              optionIds.Contains(oic.CustomizationOptionId.Value))
                .ToList();

            foreach (var selection in oldOrderSelections)
            {
                selection.CustomizationOptionId = null;
            }

            _context.CustomizationOptions.RemoveRange(group.CustomizationOptions);
            _context.CustomizationGroups.Remove(group);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Customization group deleted. Existing order records remain safe.";
            return RedirectToAction("ManageCustomizations", new { id = menuItemId });
        }

        private CatererProfile? GetCurrentCatererProfile()
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (int.TryParse(userIdValue, out int userId))
            {
                return _context.CatererProfiles.FirstOrDefault(c => c.UserId == userId);
            }

            var email = User.FindFirst(ClaimTypes.Email)?.Value;

            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            var currentUser = _context.Users.FirstOrDefault(u => u.Email == email);

            if (currentUser == null)
            {
                return null;
            }

            return _context.CatererProfiles.FirstOrDefault(c => c.UserId == currentUser.UserId);
        }

        private MenuItem? GetOwnedMenuItem(int menuItemId)
        {
            var catererProfile = GetCurrentCatererProfile();

            if (catererProfile == null)
            {
                return null;
            }

            return _context.MenuItems
                .FirstOrDefault(m =>
                    m.MenuItemId == menuItemId &&
                    m.CatererProfileId == catererProfile.CatererProfileId);
        }

        private bool IsOwnedByCurrentCaterer(MenuItem menuItem)
        {
            var catererProfile = GetCurrentCatererProfile();

            if (catererProfile == null)
            {
                return false;
            }

            return menuItem.CatererProfileId == catererProfile.CatererProfileId;
        }

        private async Task<IFormFile?> CheckPhotoAsync(CatererMenuFormViewModel model)
        {
            var photo = model.ImageFile is { Length: > 0 } ? model.ImageFile : null;

            if (photo != null && !await ImageUploads.IsImageAsync(photo))
            {
                ModelState.AddModelError("ImageFile", ImageUploads.Rule);
            }

            return photo;
        }

        private static string GetCatererProfileImageOrDefault(CatererProfile catererProfile)
        {
            return string.IsNullOrWhiteSpace(catererProfile.ProfileImagePath)
                ? "/images/no-photo.svg"
                : catererProfile.ProfileImagePath;
        }
    }
}
