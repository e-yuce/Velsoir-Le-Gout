using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.ViewModels;

namespace Project.Services
{
    public class CartService : ICartService
    {
        private readonly VelsoirLeGoutContext _context;

        public CartService(VelsoirLeGoutContext context)
        {
            _context = context;
        }

        public async Task<CartViewModel> GetCartAsync(int userId)
        {
            var lines = await _context.CartLines
                .AsNoTracking()
                .Where(l => l.UserId == userId)
                .OrderBy(l => l.CartLineId)
                .ToListAsync();

            var menuIds = lines.Select(l => l.MenuItemId).ToList();

            var menus = await _context.MenuItems
                .AsNoTracking()
                .Include(m => m.CatererProfile)
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.CustomizationOptions)
                .Where(m => menuIds.Contains(m.MenuItemId))
                .ToDictionaryAsync(m => m.MenuItemId);

            var cart = new CartViewModel();

            foreach (var line in lines)
            {
                var selections = JsonSerializer.Deserialize<Dictionary<int, int>>(line.Selections)!;
                var item = PackagePricing.Price(menus[line.MenuItemId], line.Guests, selections);

                item.CartItemId = line.CartLineId;
                cart.Items.Add(item);
            }

            cart.TotalPrice = cart.Items.Sum(i => i.Subtotal);

            return cart;
        }

        public async Task AddAsync(int userId, int menuItemId, int guests, IReadOnlyDictionary<int, int> selections)
        {
            _context.CartLines.Add(new CartLine
            {
                UserId = userId,
                MenuItemId = menuItemId,
                Guests = guests,
                Selections = JsonSerializer.Serialize(selections)
            });

            await _context.SaveChangesAsync();
        }

        public async Task RemoveAsync(int userId, int cartLineId)
        {
            await _context.CartLines
                .Where(l => l.UserId == userId && l.CartLineId == cartLineId)
                .ExecuteDeleteAsync();
        }

        public async Task ClearAsync(int userId)
        {
            await _context.CartLines
                .Where(l => l.UserId == userId)
                .ExecuteDeleteAsync();
        }
    }
}
