using Project.Models;

namespace Project.Services
{
    public class LiveCallService : ILiveCallService
    {
        public string GenerateRoomName(Order order)
        {
            return $"velsoir-order-{order.OrderId}-{order.RoomToken}";
        }

        /// <summary>Calls are for planning the event, so they open once the order is paid and stay open unless it is called off.</summary>
        public static bool IsOpen(Order order) =>
            order.PaymentStatus != PaymentStatus.Unpaid && !BookingRules.FreesTheDay.Contains(order.OrderStatus);

        public bool CanAccessLiveCall(Order order, int currentUserId, string currentRole)
        {
            if (!IsOpen(order))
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
