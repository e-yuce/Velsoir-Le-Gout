using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Project.Controllers
{
    [Authorize(Roles = "Caterer")]
    public class CatererOrdersController : Controller
    {
        private readonly VelsoirLeGoutContext _context;

        public CatererOrdersController(VelsoirLeGoutContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? highlightOrderId = null)
        {
            int? currentUserId = GetCurrentUserId();

            if (currentUserId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var catererProfile = await _context.CatererProfiles
                .FirstOrDefaultAsync(c => c.UserId == currentUserId.Value);

            if (catererProfile == null)
            {
                TempData["ErrorMessage"] = "Caterer profile could not be found.";
                return RedirectToAction("Dashboard", "Caterer");
            }

            var notifications = await _context.CatererNotifications
                .Include(n => n.SenderUser)
                .Include(n => n.Order)
                .Where(n => n.CatererProfileId == catererProfile.CatererProfileId)
                .OrderBy(n => n.IsRead)
                .ThenByDescending(n => n.CreatedAt)
                .Take(12)
                .ToListAsync();

            int unreadCount = await _context.CatererNotifications
                .CountAsync(n =>
                    n.CatererProfileId == catererProfile.CatererProfileId &&
                    n.IsRead == false);

            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Refund)
                .Include(o => o.StatusChanges)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.OrderItemCustomizations)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                        .ThenInclude(mi => mi.CatererProfile)
                .Where(o => o.CatererProfileId == catererProfile.CatererProfileId && o.Payment.PaidAt != null)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            ViewBag.CatererNotifications = notifications;
            ViewBag.UnreadNotificationCount = unreadCount;
            ViewBag.HighlightOrderId = highlightOrderId;

            return View(orders);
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
    }
}