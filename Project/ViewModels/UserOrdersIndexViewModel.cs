using Project.Models;

namespace Project.ViewModels
{
    public class UserOrdersIndexViewModel
    {
        public string? SearchTerm { get; set; }

        public OrderStatus? OrderStatusFilter { get; set; }

        public PaymentStatus? PaymentStatusFilter { get; set; }

        public int CurrentPage { get; set; }

        public int TotalPages { get; set; }

        public int TotalItems { get; set; }

        public int PageSize { get; set; }

        public List<Order> Orders { get; set; } = new List<Order>();

        public HashSet<int> RatedOrderItemIds { get; set; } = new HashSet<int>();
    }
}