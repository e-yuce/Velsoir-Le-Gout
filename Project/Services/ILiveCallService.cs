using Project.Models;

namespace Project.Services
{
    public interface ILiveCallService
    {
        string GenerateRoomName(Order order);

        bool CanAccessLiveCall(Order order, int currentUserId, string currentRole);
    }
}