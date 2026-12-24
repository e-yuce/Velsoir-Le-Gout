using Project.ViewModels;

namespace Project.Services
{
    public interface ICartService
    {
        Task<CartViewModel> GetCartAsync(int userId);

        Task AddAsync(int userId, int menuItemId, int guests, IReadOnlyDictionary<int, int> selections);

        Task RemoveAsync(int userId, int cartLineId);

        Task ClearAsync(int userId);
    }
}
