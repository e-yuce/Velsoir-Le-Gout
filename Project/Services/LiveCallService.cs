using System.Security.Cryptography;
using System.Text;
using Project.Models;

namespace Project.Services
{
    public class LiveCallService : ILiveCallService
    {
        private readonly IConfiguration _configuration;

        public LiveCallService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateRoomName(Order order)
        {
            string secret = _configuration["LiveCall:RoomSecret"]
                ?? "VelsoirLocalDevelopmentSecretChangeMe";

            string rawValue = $"VelsoirLeGout-Order-{order.OrderId}-{secret}";

            using var sha256 = SHA256.Create();

            byte[] hashBytes = sha256.ComputeHash(
                Encoding.UTF8.GetBytes(rawValue)
            );

            string shortHash = Convert.ToHexString(hashBytes)
                .ToLowerInvariant()
                .Substring(0, 12);

            return $"velsoir-order-{order.OrderId}-{shortHash}";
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
                return order.OrderItems.Any(item =>
                    item.MenuItem != null &&
                    item.MenuItem.CatererProfile != null &&
                    item.MenuItem.CatererProfile.UserId == currentUserId);
            }

            return false;
        }
    }
}