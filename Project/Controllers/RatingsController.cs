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
    public class RatingsController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly ILogService _logService;

        public RatingsController(VelsoirLeGoutContext context, ILogService logService)
        {
            _context = context;
            _logService = logService;
        }

        [HttpGet]
        public IActionResult Create(int orderItemId)
        {
            int? userId = GetCurrentUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var orderItem = _context.OrderItems
                .Include(oi => oi.Order)
                .Include(oi => oi.MenuItem)
                    .ThenInclude(m => m.CatererProfile)
                .FirstOrDefault(oi => oi.OrderItemId == orderItemId);

            if (orderItem == null)
            {
                return NotFound();
            }

            if (orderItem.Order.UserId != userId.Value)
            {
                return Forbid();
            }

            if (orderItem.Order.OrderStatus != OrderStatus.Completed)
            {
                TempData["ErrorMessage"] = "You can only rate completed orders.";
                return RedirectToAction("MyOrders", "Orders");
            }

            bool alreadyRated = _context.Ratings.Any(r =>
                r.UserId == userId.Value &&
                r.OrderItemId == orderItemId);

            if (alreadyRated)
            {
                TempData["ErrorMessage"] = "You already rated this item.";
                return RedirectToAction("MyOrders", "Orders");
            }

            var viewModel = new RatingCreateViewModel
            {
                OrderId = orderItem.OrderId,
                OrderItemId = orderItem.OrderItemId,
                MenuItemId = orderItem.MenuItemId,
                CatererProfileId = orderItem.MenuItem.CatererProfileId,
                MenuItemName = orderItem.MenuItemName,
                CatererName = orderItem.MenuItem.CatererProfile.BrandName
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RatingCreateViewModel model)
        {
            int? userId = GetCurrentUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var currentUser = _context.Users.FirstOrDefault(u => u.UserId == userId.Value);

            var orderItem = _context.OrderItems
                .Include(oi => oi.Order)
                .Include(oi => oi.MenuItem)
                    .ThenInclude(m => m.CatererProfile)
                .FirstOrDefault(oi => oi.OrderItemId == model.OrderItemId);

            if (orderItem == null)
            {
                return NotFound();
            }

            if (orderItem.Order.UserId != userId.Value)
            {
                return Forbid();
            }

            if (orderItem.Order.OrderStatus != OrderStatus.Completed)
            {
                ModelState.AddModelError("", "You can only rate completed orders.");
            }

            bool alreadyRated = _context.Ratings.Any(r =>
                r.UserId == userId.Value &&
                r.OrderItemId == model.OrderItemId);

            if (alreadyRated)
            {
                ModelState.AddModelError("", "You already rated this item.");
            }

            if (!ModelState.IsValid)
            {
                model.OrderId = orderItem.OrderId;
                model.MenuItemId = orderItem.MenuItemId;
                model.CatererProfileId = orderItem.MenuItem.CatererProfileId;
                model.MenuItemName = orderItem.MenuItemName;
                model.CatererName = orderItem.MenuItem.CatererProfile.BrandName;

                return View(model);
            }

            var rating = new Rating
            {
                UserId = userId.Value,
                OrderId = orderItem.OrderId,
                OrderItemId = orderItem.OrderItemId,
                MenuItemId = orderItem.MenuItemId,
                CatererProfileId = orderItem.MenuItem.CatererProfileId,
                MenuRating = model.MenuRating,
                CatererRating = model.CatererRating,
                Comment = model.Comment,
                CreatedAt = DateTime.UtcNow
            };

            _context.Ratings.Add(rating);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "RatingSubmitted",
                $"User submitted rating for order item #{orderItem.OrderItemId}. Menu rating: {model.MenuRating}, Caterer rating: {model.CatererRating}.",
                userId.Value,
                currentUser?.Email
            );

            TempData["SuccessMessage"] = "Thank you. Your rating has been submitted.";
            return RedirectToAction("MyOrders", "Orders");
        }

        private int? GetCurrentUserId()
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userIdValue))
            {
                return null;
            }

            return int.Parse(userIdValue);
        }
    }
}