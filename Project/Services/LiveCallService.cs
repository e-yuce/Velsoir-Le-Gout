using Project.Models;

namespace Project.Services
{
    public class LiveCallService : ILiveCallService
    {
        public string GenerateRoomName(Order order)
        {
            return $"velsoir-order-{order.OrderId}-{order.RoomToken}";
        }

        public bool CanAccessLiveCall(Order order, int currentUserId, string currentRole)
        {
            bool orderIsCompletedAndPaid =
                string.Equals(order.OrderStatus, "Completed", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(order.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase);

            if (!orderIsCompletedAndPaid)
            {
                return false;
            }

            if (string.Equals(currentRole, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(currentRole, "User", StringComparison.OrdinalIgnoreCase))
            {
                return order.UserId == currentUserId;
            }

            if (string.Equals(currentRole, "Caterer", StringComparison.OrdinalIgnoreCase))
            {
                return order.CatererProfile.UserId == currentUserId;
            }

            return false;
        }
    }
}
