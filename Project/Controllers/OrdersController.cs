using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "User")]
    public class OrdersController : Controller
    {
        private readonly VelsoirLeGoutContext _context;

        public OrdersController(VelsoirLeGoutContext context)
        {
            _context = context;
        }

        public IActionResult MyOrders(
            string? searchTerm,
            string orderStatusFilter = "All",
            string paymentStatusFilter = "All",
            int page = 1)
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userIdValue))
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = int.Parse(userIdValue);

            int pageSize = 5;

            var query = _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.OrderItemCustomizations)
                .Where(o => o.UserId == userId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string trimmedSearch = searchTerm.Trim();

                bool searchIsNumber = int.TryParse(trimmedSearch, out int searchedOrderId);

                query = query.Where(o =>
                    (searchIsNumber && o.OrderId == searchedOrderId) ||
                    o.OrderItems.Any(i => i.MenuItemName.Contains(trimmedSearch)));
            }

            if (orderStatusFilter == "Completed")
            {
                query = query.Where(o => o.OrderStatus == "Completed");
            }
            else if (orderStatusFilter == "Pending")
            {
                query = query.Where(o => o.OrderStatus == "Pending");
            }
            else if (orderStatusFilter == "Cancelled")
            {
                query = query.Where(o => o.OrderStatus == "Cancelled");
            }

            if (paymentStatusFilter == "Paid")
            {
                query = query.Where(o => o.PaymentStatus == "Paid");
            }
            else if (paymentStatusFilter == "Unpaid")
            {
                query = query.Where(o => o.PaymentStatus == "Unpaid");
            }
            else if (paymentStatusFilter == "Failed")
            {
                query = query.Where(o => o.PaymentStatus == "Failed");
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

            var orders = query
                .OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var ratedOrderItemIds = _context.Ratings
                .Where(r => r.UserId == userId)
                .Select(r => r.OrderItemId)
                .ToHashSet();

            var viewModel = new UserOrdersIndexViewModel
            {
                SearchTerm = searchTerm,
                OrderStatusFilter = orderStatusFilter,
                PaymentStatusFilter = paymentStatusFilter,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalItems = totalItems,
                PageSize = pageSize,
                Orders = orders,
                RatedOrderItemIds = ratedOrderItemIds
            };

            return View(viewModel);
        }
    }
}