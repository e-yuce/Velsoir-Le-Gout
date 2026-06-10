using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogService _logService;

        public AdminController(
            VelsoirLeGoutContext context,
            IWebHostEnvironment environment,
            ILogService logService)
        {
            _context = context;
            _environment = environment;
            _logService = logService;
        }

        public IActionResult Index()
        {
            ViewBag.TotalUsers = _context.Users.Count();
            ViewBag.TotalCaterers = _context.CatererProfiles.Count();
            ViewBag.TotalMenus = _context.MenuItems.Count();
            ViewBag.ActiveMenus = _context.MenuItems.Count(m => m.IsAvailable == true);
            ViewBag.TotalOrders = _context.Orders.Count();
            ViewBag.TotalRatings = _context.Ratings.Count();
            ViewBag.TotalLogs = _context.SystemLogs.Count();

            ViewBag.TotalRevenue = _context.Orders
                .Where(o => o.PaymentStatus == "Paid")
                .Select(o => (decimal?)o.TotalPrice)
                .Sum() ?? 0;

            return View();
        }

        public IActionResult Logs(
            string? searchTerm,
            string eventType = "All",
            int page = 1)
        {
            int pageSize = 20;

            if (page < 1)
            {
                page = 1;
            }

            var query = _context.SystemLogs
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string trimmedSearch = searchTerm.Trim();

                query = query.Where(l =>
                    l.EventType.Contains(trimmedSearch) ||
                    l.Message.Contains(trimmedSearch) ||
                    (l.UserEmail != null && l.UserEmail.Contains(trimmedSearch)) ||
                    (l.IpAddress != null && l.IpAddress.Contains(trimmedSearch)));
            }

            if (!string.IsNullOrWhiteSpace(eventType) && eventType != "All")
            {
                query = query.Where(l => l.EventType == eventType);
            }

            int totalLogs = query.Count();
            int totalPages = (int)Math.Ceiling(totalLogs / (double)pageSize);

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var logs = query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var eventTypes = _context.SystemLogs
                .AsNoTracking()
                .Select(l => l.EventType)
                .Distinct()
                .OrderBy(e => e)
                .ToList();

            var viewModel = new AdminLogsViewModel
            {
                SearchTerm = searchTerm,
                EventType = string.IsNullOrWhiteSpace(eventType) ? "All" : eventType,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalLogs = totalLogs,
                EventTypes = eventTypes,
                Logs = logs
            };

            return View(viewModel);
        }

        public IActionResult Menus(
            string? searchTerm,
            string catererFilter = "All",
            string availabilityFilter = "All",
            int page = 1)
        {
            int pageSize = 10;

            var query = _context.MenuItems
                .Include(m => m.CatererProfile)
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.CustomizationOptions)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string trimmedSearch = searchTerm.Trim();

                query = query.Where(m =>
                    m.Name.Contains(trimmedSearch) ||
                    (m.Description != null && m.Description.Contains(trimmedSearch)) ||
                    m.CatererProfile.BrandName.Contains(trimmedSearch));
            }

            if (!string.IsNullOrWhiteSpace(catererFilter) && catererFilter != "All")
            {
                query = query.Where(m => m.CatererProfile.BrandName == catererFilter);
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

            var menuItems = query
                .OrderByDescending(m => m.MenuItemId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var catererNames = _context.CatererProfiles
                .OrderBy(c => c.BrandName)
                .Select(c => c.BrandName)
                .ToList();

            var viewModel = new AdminMenusIndexViewModel
            {
                SearchTerm = searchTerm,
                CatererFilter = catererFilter,
                AvailabilityFilter = availabilityFilter,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalItems = totalItems,
                PageSize = pageSize,
                CatererNames = catererNames,
                MenuItems = menuItems
            };

            return View(viewModel);
        }

        [HttpGet]
        public IActionResult EditMenu(int id)
        {
            var menuItem = _context.MenuItems
                .Include(m => m.CatererProfile)
                .FirstOrDefault(m => m.MenuItemId == id);

            if (menuItem == null)
            {
                return NotFound();
            }

            var viewModel = new AdminMenuEditViewModel
            {
                MenuItemId = menuItem.MenuItemId,
                Name = menuItem.Name,
                Description = menuItem.Description ?? string.Empty,
                BasePrice = menuItem.BasePrice,
                MinimumOrderQuantity = menuItem.MinimumOrderQuantity,
                CatererProfileId = menuItem.CatererProfileId,
                IsAvailable = menuItem.IsAvailable,
                ExistingImagePath = menuItem.ImagePath,
                CatererOptions = GetCatererOptions(menuItem.CatererProfileId)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMenu(AdminMenuEditViewModel model)
        {
            model.CatererOptions = GetCatererOptions(model.CatererProfileId);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var menuItem = _context.MenuItems
                .FirstOrDefault(m => m.MenuItemId == model.MenuItemId);

            if (menuItem == null)
            {
                return NotFound();
            }

            bool catererExists = _context.CatererProfiles
                .Any(c => c.CatererProfileId == model.CatererProfileId);

            if (!catererExists)
            {
                ModelState.AddModelError("", "Selected caterer does not exist.");
                return View(model);
            }

            string oldName = menuItem.Name;
            decimal oldPrice = menuItem.BasePrice;
            int oldMinimum = menuItem.MinimumOrderQuantity;
            int oldCatererId = menuItem.CatererProfileId;
            bool oldAvailability = menuItem.IsAvailable;

            menuItem.Name = model.Name.Trim();
            menuItem.Description = model.Description.Trim();
            menuItem.BasePrice = model.BasePrice;
            menuItem.MinimumOrderQuantity = model.MinimumOrderQuantity;
            menuItem.CatererProfileId = model.CatererProfileId;
            menuItem.IsAvailable = model.IsAvailable;
            menuItem.UpdatedAt = DateTime.Now;
            menuItem.ImagePath = await SaveMenuImageAsync(model.ImageFile, model.ExistingImagePath);

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "AdminMenuUpdated",
                $"Admin updated menu #{menuItem.MenuItemId}. OldName='{oldName}', NewName='{menuItem.Name}', OldPrice='{oldPrice}', NewPrice='{menuItem.BasePrice}', OldMin='{oldMinimum}', NewMin='{menuItem.MinimumOrderQuantity}', OldCatererId='{oldCatererId}', NewCatererId='{menuItem.CatererProfileId}', OldAvailable='{oldAvailability}', NewAvailable='{menuItem.IsAvailable}'.",
                GetCurrentAdminUserId(),
                GetCurrentAdminEmail()
            );

            TempData["SuccessMessage"] = "Menu updated by admin.";
            return RedirectToAction("Menus");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleMenuAvailability(int id)
        {
            var menuItem = _context.MenuItems.FirstOrDefault(m => m.MenuItemId == id);

            if (menuItem == null)
            {
                return NotFound();
            }

            menuItem.IsAvailable = !menuItem.IsAvailable;
            menuItem.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "AdminMenuAvailabilityChanged",
                $"Admin changed availability for menu #{menuItem.MenuItemId} ({menuItem.Name}) to {menuItem.IsAvailable}.",
                GetCurrentAdminUserId(),
                GetCurrentAdminEmail()
            );

            TempData["SuccessMessage"] = menuItem.IsAvailable
                ? "Menu enabled."
                : "Menu disabled.";

            return RedirectToAction("Menus");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DisableMenu(int id)
        {
            var menuItem = _context.MenuItems.FirstOrDefault(m => m.MenuItemId == id);

            if (menuItem == null)
            {
                return NotFound();
            }

            menuItem.IsAvailable = false;
            menuItem.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "AdminMenuDisabled",
                $"Admin disabled menu #{menuItem.MenuItemId} ({menuItem.Name}).",
                GetCurrentAdminUserId(),
                GetCurrentAdminEmail()
            );

            TempData["SuccessMessage"] = "Menu disabled. Existing orders remain safe.";
            return RedirectToAction("Menus");
        }

        [HttpGet]
        public IActionResult ManageCustomizations(int id)
        {
            var menuItem = _context.MenuItems
                .Include(m => m.CatererProfile)
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.CustomizationOptions)
                .FirstOrDefault(m => m.MenuItemId == id);

            if (menuItem == null)
            {
                return NotFound();
            }

            var viewModel = new CustomizationManagementViewModel
            {
                MenuItemId = menuItem.MenuItemId,
                MenuItemName = $"{menuItem.Name} ({menuItem.CatererProfile.BrandName})",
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
            int maxSelection)
        {
            var menuItem = _context.MenuItems.FirstOrDefault(m => m.MenuItemId == menuItemId);

            if (menuItem == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(groupName))
            {
                TempData["ErrorMessage"] = "Group name is required.";
                return RedirectToAction("ManageCustomizations", new { id = menuItemId });
            }

            if (selectionType != "Single" && selectionType != "Multiple")
            {
                selectionType = "Single";
            }

            if (minSelection < 0)
            {
                minSelection = 0;
            }

            if (maxSelection < 1)
            {
                maxSelection = 1;
            }

            if (selectionType == "Single")
            {
                minSelection = isRequired ? 1 : 0;
                maxSelection = 1;
            }

            if (minSelection > maxSelection)
            {
                minSelection = maxSelection;
            }

            int currentMaxOrder = _context.CustomizationGroups
                .Where(g => g.MenuItemId == menuItemId)
                .Select(g => (int?)g.DisplayOrder)
                .Max() ?? 0;

            var group = new CustomizationGroup
            {
                MenuItemId = menuItemId,
                GroupName = groupName.Trim(),
                SelectionType = selectionType,
                IsRequired = isRequired,
                MinSelection = minSelection,
                MaxSelection = maxSelection,
                DisplayOrder = currentMaxOrder + 1
            };

            _context.CustomizationGroups.Add(group);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "AdminCustomizationGroupAdded",
                $"Admin added customization group '{group.GroupName}' to menu #{menuItemId}.",
                GetCurrentAdminUserId(),
                GetCurrentAdminEmail()
            );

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
            bool isAvailable)
        {
            var group = _context.CustomizationGroups
                .Include(g => g.MenuItem)
                .FirstOrDefault(g => g.CustomizationGroupId == customizationGroupId);

            if (group == null || group.MenuItemId != menuItemId)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(optionName))
            {
                TempData["ErrorMessage"] = "Option name is required.";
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
                DisplayOrder = currentMaxOrder + 1
            };

            _context.CustomizationOptions.Add(option);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "AdminCustomizationOptionAdded",
                $"Admin added option '{option.OptionName}' to customization group #{customizationGroupId} for menu #{menuItemId}.",
                GetCurrentAdminUserId(),
                GetCurrentAdminEmail()
            );

            TempData["SuccessMessage"] = "Customization option added.";
            return RedirectToAction("ManageCustomizations", new { id = menuItemId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustomizationOption(int menuItemId, int optionId)
        {
            var option = _context.CustomizationOptions
                .Include(o => o.CustomizationGroup)
                .FirstOrDefault(o => o.CustomizationOptionId == optionId);

            if (option == null || option.CustomizationGroup.MenuItemId != menuItemId)
            {
                return NotFound();
            }

            var linkedOrderSelections = _context.OrderItemCustomizations
                .Where(oic => oic.CustomizationOptionId.HasValue &&
                              oic.CustomizationOptionId.Value == option.CustomizationOptionId)
                .ToList();

            foreach (var selection in linkedOrderSelections)
            {
                selection.CustomizationOptionId = null;
            }

            string optionName = option.OptionName;

            _context.CustomizationOptions.Remove(option);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "AdminCustomizationOptionDeleted",
                $"Admin deleted option '{optionName}' from menu #{menuItemId}. Old order text remains stored.",
                GetCurrentAdminUserId(),
                GetCurrentAdminEmail()
            );

            TempData["SuccessMessage"] = "Customization option deleted.";
            return RedirectToAction("ManageCustomizations", new { id = menuItemId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustomizationGroup(int menuItemId, int groupId)
        {
            var group = _context.CustomizationGroups
                .Include(g => g.CustomizationOptions)
                .FirstOrDefault(g => g.CustomizationGroupId == groupId && g.MenuItemId == menuItemId);

            if (group == null)
            {
                return NotFound();
            }

            var optionIds = group.CustomizationOptions
                .Select(o => o.CustomizationOptionId)
                .ToList();

            var linkedOrderSelections = _context.OrderItemCustomizations
                .Where(oic => oic.CustomizationOptionId.HasValue &&
                              optionIds.Contains(oic.CustomizationOptionId.Value))
                .ToList();

            foreach (var selection in linkedOrderSelections)
            {
                selection.CustomizationOptionId = null;
            }

            string groupName = group.GroupName;

            _context.CustomizationOptions.RemoveRange(group.CustomizationOptions);
            _context.CustomizationGroups.Remove(group);

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "AdminCustomizationGroupDeleted",
                $"Admin deleted customization group '{groupName}' from menu #{menuItemId}. Old order text remains stored.",
                GetCurrentAdminUserId(),
                GetCurrentAdminEmail()
            );

            TempData["SuccessMessage"] = "Customization group deleted.";
            return RedirectToAction("ManageCustomizations", new { id = menuItemId });
        }

        private List<SelectListItem> GetCatererOptions(int selectedCatererProfileId)
        {
            return _context.CatererProfiles
                .OrderBy(c => c.BrandName)
                .Select(c => new SelectListItem
                {
                    Value = c.CatererProfileId.ToString(),
                    Text = c.BrandName,
                    Selected = c.CatererProfileId == selectedCatererProfileId
                })
                .ToList();
        }

        private async Task<string> SaveMenuImageAsync(IFormFile? imageFile, string? existingImagePath)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return string.IsNullOrWhiteSpace(existingImagePath)
                    ? "/theme/assets/images/listing-01.jpg"
                    : existingImagePath;
            }

            string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
            string extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                return string.IsNullOrWhiteSpace(existingImagePath)
                    ? "/theme/assets/images/listing-01.jpg"
                    : existingImagePath;
            }

            string uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "menu");

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            string fileName = $"{Guid.NewGuid()}{extension}";
            string filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return $"/uploads/menu/{fileName}";
        }

        private int? GetCurrentAdminUserId()
        {
            string? userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (int.TryParse(userIdValue, out int userId))
            {
                return userId;
            }

            return null;
        }

        private string? GetCurrentAdminEmail()
        {
            return User.FindFirst(ClaimTypes.Email)?.Value;
        }
    }
}