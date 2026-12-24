using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "User,Caterer")]
    public class ProfileController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogService _logService;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(
            VelsoirLeGoutContext context,
            IConfiguration configuration,
            ILogService logService,
            IWebHostEnvironment environment)
        {
            _context = context;
            _configuration = configuration;
            _logService = logService;
            _environment = environment;
        }

        [HttpGet]
        public IActionResult Edit()
        {
            if (User.IsInRole("Caterer"))
            {
                return RedirectToAction("EditCaterer");
            }

            return RedirectToAction("EditUser");
        }

        [HttpGet]
        public async Task<IActionResult> EditUser()
        {
            if (!User.IsInRole("User"))
            {
                return Forbid();
            }

            var user = await GetCurrentUserAsync();

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = new UserProfileEditViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Address = user.Address,
                Latitude = user.Latitude,
                Longitude = user.Longitude,
                MaxDistanceKm = user.MaxDistanceKm ?? 50m,
                GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"] ?? string.Empty
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(UserProfileEditViewModel model)
        {
            if (!User.IsInRole("User"))
            {
                return Forbid();
            }

            var user = await GetCurrentUserAsync();

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            model.Email = user.Email;
            model.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"] ?? string.Empty;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
            user.Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();
            user.Latitude = model.Latitude;
            user.Longitude = model.Longitude;
            user.MaxDistanceKm = model.MaxDistanceKm;

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "UserProfileUpdated",
                "User updated profile and location information.",
                user.UserId,
                user.Email
            );

            TempData["SuccessMessage"] = "Profile updated successfully.";
            return RedirectToAction("EditUser");
        }

        [HttpGet]
        public async Task<IActionResult> EditCaterer()
        {
            if (!User.IsInRole("Caterer"))
            {
                return Forbid();
            }

            var user = await GetCurrentUserAsync();

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var catererProfile = await _context.CatererProfiles
                .FirstOrDefaultAsync(c => c.UserId == user.UserId);

            if (catererProfile == null)
            {
                catererProfile = new CatererProfile
                {
                    UserId = user.UserId,
                    BrandName = user.FullName,
                    Description = "New catering partner",
                    Address = null,
                    IsApproved = true,
                    ProfileImagePath = "/theme/assets/images/listing-01.jpg"
                };

                _context.CatererProfiles.Add(catererProfile);
                await _context.SaveChangesAsync();
            }

            var viewModel = new CatererProfileEditViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                BrandName = catererProfile.BrandName,
                Description = catererProfile.Description,
                Address = catererProfile.Address,
                Latitude = catererProfile.Latitude,
                Longitude = catererProfile.Longitude,
                ProfileImagePath = catererProfile.ProfileImagePath,
                GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"] ?? string.Empty
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCaterer(CatererProfileEditViewModel model)
        {
            if (!User.IsInRole("Caterer"))
            {
                return Forbid();
            }

            var user = await GetCurrentUserAsync();

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var catererProfile = await _context.CatererProfiles
                .FirstOrDefaultAsync(c => c.UserId == user.UserId);

            if (catererProfile == null)
            {
                catererProfile = new CatererProfile
                {
                    UserId = user.UserId,
                    BrandName = model.BrandName,
                    IsApproved = true,
                    ProfileImagePath = "/theme/assets/images/listing-01.jpg"
                };

                _context.CatererProfiles.Add(catererProfile);
            }

            model.Email = user.Email;
            model.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"] ?? string.Empty;
            model.ProfileImagePath = catererProfile.ProfileImagePath;

            if (!IsValidImageFile(model.ProfileImageFile))
            {
                ModelState.AddModelError("ProfileImageFile", "Profile image must be .jpg, .jpeg, .png, or .webp and maximum 5 MB.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();

            catererProfile.BrandName = model.BrandName.Trim();
            catererProfile.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            catererProfile.Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();
            catererProfile.Latitude = model.Latitude;
            catererProfile.Longitude = model.Longitude;

            string profileImagePath = await SaveCatererProfileImageAsync(
                model.ProfileImageFile,
                catererProfile.ProfileImagePath,
                user.UserId
            );

            catererProfile.ProfileImagePath = profileImagePath;

            var catererMenus = await _context.MenuItems
                .Where(m => m.CatererProfileId == catererProfile.CatererProfileId)
                .ToListAsync();

            foreach (var menu in catererMenus)
            {
                menu.ImagePath = profileImagePath;
                menu.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "CatererProfileUpdated",
                $"Caterer updated profile/location/profile image information. Brand: {catererProfile.BrandName}.",
                user.UserId,
                user.Email
            );

            TempData["SuccessMessage"] = "Caterer profile updated successfully.";
            return RedirectToAction("EditCaterer");
        }

        private async Task<User?> GetCurrentUserAsync()
        {
            string? userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdValue, out int userId))
            {
                return null;
            }

            return await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        }

        private bool IsValidImageFile(IFormFile? imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return true;
            }

            if (imageFile.Length > 5 * 1024 * 1024)
            {
                return false;
            }

            string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
            string extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

            return allowedExtensions.Contains(extension);
        }

        private async Task<string> SaveCatererProfileImageAsync(
            IFormFile? imageFile,
            string? existingImagePath,
            int userId)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return string.IsNullOrWhiteSpace(existingImagePath)
                    ? "/theme/assets/images/listing-01.jpg"
                    : existingImagePath;
            }

            string extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

            string uploadsFolder = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "caterers",
                "profile"
            );

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            string fileName = $"caterer-{userId}-{Guid.NewGuid():N}{extension}";
            string filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return $"/uploads/caterers/profile/{fileName}";
        }
    }
}