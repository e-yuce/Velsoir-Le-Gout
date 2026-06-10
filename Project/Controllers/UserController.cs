using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "User")]
    public class UserController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IGoogleMapsService _googleMapsService;
        private readonly ILogService _logService;

        public UserController(
            VelsoirLeGoutContext context,
            IGoogleMapsService googleMapsService,
            ILogService logService)
        {
            _context = context;
            _googleMapsService = googleMapsService;
            _logService = logService;
        }

        [HttpGet]
        public IActionResult Location()
        {
            var user = GetCurrentUser();

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = new UserLocationViewModel
            {
                Address = user.Address ?? string.Empty,
                Latitude = user.Latitude,
                Longitude = user.Longitude,
                MaxDistanceKm = user.MaxDistanceKm ?? 50
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Location(UserLocationViewModel model)
        {
            var user = GetCurrentUser();

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var geocodeResult = await _googleMapsService.GeocodeAddressAsync(model.Address);

            if (!geocodeResult.Success || geocodeResult.Latitude == null || geocodeResult.Longitude == null)
            {
                ModelState.AddModelError("", geocodeResult.ErrorMessage ?? "Could not find this address with Google Maps.");
                await _logService.LogAsync(
                    "GoogleMapsGeocodingError",
                    geocodeResult.ErrorMessage ?? "User location geocoding failed.",
                    user.UserId,
                    user.Email
                );

                return View(model);
            }

            user.Address = geocodeResult.FormattedAddress ?? model.Address;
            user.Latitude = geocodeResult.Latitude;
            user.Longitude = geocodeResult.Longitude;
            user.MaxDistanceKm = model.MaxDistanceKm;

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "UserLocationUpdated",
                $"User updated location to {user.Address} with max distance {user.MaxDistanceKm} km.",
                user.UserId,
                user.Email
            );

            var updatedModel = new UserLocationViewModel
            {
                Address = user.Address ?? string.Empty,
                Latitude = user.Latitude,
                Longitude = user.Longitude,
                MaxDistanceKm = user.MaxDistanceKm ?? 50,
                Message = "Location saved successfully using Google Maps."
            };

            return View(updatedModel);
        }

        private User? GetCurrentUser()
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userIdValue))
            {
                return null;
            }

            int userId = int.Parse(userIdValue);

            return _context.Users.FirstOrDefault(u => u.UserId == userId);
        }
    }
}