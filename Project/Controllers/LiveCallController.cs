using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "User,Caterer,Admin")]
    public class LiveCallController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly ILiveCallService _liveCallService;
        private readonly ILogService _logService;

        public LiveCallController(
            VelsoirLeGoutContext context,
            ILiveCallService liveCallService,
            ILogService logService)
        {
            _context = context;
            _liveCallService = liveCallService;
            _logService = logService;
        }

        [HttpGet]
        public async Task<IActionResult> Room(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.OrderItemCustomizations)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                        .ThenInclude(mi => mi.CatererProfile)
                            .ThenInclude(cp => cp.User)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
            {
                return NotFound();
            }

            int? currentUserId = GetCurrentUserId();
            string currentRole = GetCurrentRole();

            if (currentUserId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            bool canAccess = _liveCallService.CanAccessLiveCall(
                order,
                currentUserId.Value,
                currentRole
            );

            if (!canAccess)
            {
                await _logService.LogAsync(
                    "LiveCallAccessDenied",
                    $"Live call access denied for order #{order.OrderId}. Role: {currentRole}.",
                    currentUserId,
                    User.FindFirst(ClaimTypes.Email)?.Value
                );

                TempData["ErrorMessage"] =
                    "You can only join live calls for completed and paid orders that belong to your account.";

                return Forbid();
            }

            if (string.Equals(currentRole, "User", StringComparison.OrdinalIgnoreCase))
            {
                await CreateLiveCallRequestNotificationsAsync(order, currentUserId.Value);
            }

            if (string.Equals(currentRole, "Caterer", StringComparison.OrdinalIgnoreCase))
            {
                await MarkLiveCallNotificationsAsReadForCatererAsync(order, currentUserId.Value);
            }

            string roomName = _liveCallService.GenerateRoomName(order);

            string catererNames = string.Join(", ",
                order.OrderItems
                    .Where(i => i.MenuItem?.CatererProfile != null)
                    .Select(i => i.MenuItem!.CatererProfile.BrandName)
                    .Distinct()
                    .OrderBy(name => name)
            );

            var viewModel = new LiveCallRoomViewModel
            {
                OrderId = order.OrderId,
                RoomName = roomName,
                DisplayName = GetDisplayName(),
                UserRole = currentRole,
                CustomerName = order.User?.FullName ?? "Customer",
                CatererNames = string.IsNullOrWhiteSpace(catererNames)
                    ? "Catering Partner"
                    : catererNames,
                OrderStatus = order.OrderStatus,
                PaymentStatus = order.PaymentStatus
            };

            await _logService.LogAsync(
                "LiveCallOpened",
                $"Live call room opened for order #{order.OrderId}. Room: {roomName}. Role: {currentRole}.",
                currentUserId,
                User.FindFirst(ClaimTypes.Email)?.Value
            );

            return View(viewModel);
        }

        private async Task CreateLiveCallRequestNotificationsAsync(Order order, int userId)
        {
            string customerName = order.User?.FullName ?? "Customer";

            var catererProfiles = order.OrderItems
                .Where(i => i.MenuItem?.CatererProfile != null)
                .Select(i => i.MenuItem!.CatererProfile)
                .DistinctBy(c => c.CatererProfileId)
                .ToList();

            foreach (var catererProfile in catererProfiles)
            {
                var existingNotification = await _context.CatererNotifications
                    .FirstOrDefaultAsync(n =>
                        n.CatererProfileId == catererProfile.CatererProfileId &&
                        n.OrderId == order.OrderId &&
                        n.NotificationType == "LiveCallRequested");

                string message = $"{customerName} wants a live call for Order #{order.OrderId}.";

                if (existingNotification == null)
                {
                    var notification = new CatererNotification
                    {
                        CatererProfileId = catererProfile.CatererProfileId,
                        OrderId = order.OrderId,
                        SenderUserId = userId,
                        NotificationType = "LiveCallRequested",
                        Title = "Live call requested",
                        Message = message,
                        IsRead = false,
                        CreatedAt = DateTime.Now,
                        ActionUrl = $"/LiveCall/Room?orderId={order.OrderId}"
                    };

                    _context.CatererNotifications.Add(notification);
                }
                else
                {
                    existingNotification.Message = message;
                    existingNotification.IsRead = false;
                    existingNotification.CreatedAt = DateTime.Now;
                    existingNotification.ActionUrl = $"/LiveCall/Room?orderId={order.OrderId}";
                }
            }

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "LiveCallRequested",
                $"{customerName} requested/opened live call for order #{order.OrderId}.",
                userId,
                order.User?.Email
            );
        }

        private async Task MarkLiveCallNotificationsAsReadForCatererAsync(Order order, int catererUserId)
        {
            var catererProfile = await _context.CatererProfiles
                .FirstOrDefaultAsync(c => c.UserId == catererUserId);

            if (catererProfile == null)
            {
                return;
            }

            var notifications = await _context.CatererNotifications
                .Where(n =>
                    n.CatererProfileId == catererProfile.CatererProfileId &&
                    n.OrderId == order.OrderId &&
                    n.NotificationType == "LiveCallRequested" &&
                    n.IsRead == false)
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();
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

        private string GetCurrentRole()
        {
            if (User.IsInRole("Admin"))
            {
                return "Admin";
            }

            if (User.IsInRole("Caterer"))
            {
                return "Caterer";
            }

            if (User.IsInRole("User"))
            {
                return "User";
            }

            return User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        }

        private string GetDisplayName()
        {
            string? fullName = User.Identity?.Name;

            if (!string.IsNullOrWhiteSpace(fullName))
            {
                return fullName;
            }

            string? email = User.FindFirst(ClaimTypes.Email)?.Value;

            if (!string.IsNullOrWhiteSpace(email))
            {
                return email;
            }

            return "Velsoir Guest";
        }
    }
}