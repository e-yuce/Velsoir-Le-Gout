using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Project.Controllers
{
    [Authorize(Roles = "Caterer")]
    public class CatererNotificationsController : Controller
    {
        private readonly VelsoirLeGoutContext _context;

        public CatererNotificationsController(VelsoirLeGoutContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id, string? returnUrl = null)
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
                return Forbid();
            }

            var notification = await _context.CatererNotifications
                .FirstOrDefaultAsync(n =>
                    n.CatererNotificationId == id &&
                    n.CatererProfileId == catererProfile.CatererProfileId);

            if (notification == null)
            {
                return NotFound();
            }

            notification.IsRead = true;
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "CatererOrders");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsRead()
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
                return Forbid();
            }

            var unreadNotifications = await _context.CatererNotifications
                .Where(n =>
                    n.CatererProfileId == catererProfile.CatererProfileId &&
                    n.IsRead == false)
                .ToListAsync();

            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "CatererOrders");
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