using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    [Authorize(Roles = "User")]
    public class MenuController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IConfiguration _configuration;
        private readonly IGoogleMapsService _googleMapsService;

        public MenuController(
            VelsoirLeGoutContext context,
            IConfiguration configuration,
            IGoogleMapsService googleMapsService)
        {
            _context = context;
            _configuration = configuration;
            _googleMapsService = googleMapsService;
        }

        public async Task<IActionResult> Index(
            string? searchTerm,
            string catererFilter = "All",
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string sortOrder = "Newest",
            int page = 1)
        {
            int pageSize = 9;

            var currentUser = GetCurrentUser();

            bool userHasLocation =
                currentUser != null &&
                currentUser.Latitude.HasValue &&
                currentUser.Longitude.HasValue;

            double? userLatitude = null;
            double? userLongitude = null;

            if (userHasLocation && currentUser != null)
            {
                userLatitude = Convert.ToDouble(currentUser.Latitude!.Value);
                userLongitude = Convert.ToDouble(currentUser.Longitude!.Value);
            }

            decimal userMaxDistanceKm = currentUser?.MaxDistanceKm ?? 50m;

            var query = _context.MenuItems
                .Include(m => m.CatererProfile)
                .Where(m =>
                    m.IsAvailable == true &&
                    m.CatererProfile.IsApproved == true)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string trimmedSearch = searchTerm.Trim();
                var translatedNames = MenuPresentation.MatchingNames(trimmedSearch);

                query = query.Where(m =>
                    m.Name.Contains(trimmedSearch) || translatedNames.Contains(m.Name) ||
                    (m.Description != null && m.Description.Contains(trimmedSearch)) ||
                    m.CatererProfile.BrandName.Contains(trimmedSearch) ||
                    (m.CatererProfile.Address != null && m.CatererProfile.Address.Contains(trimmedSearch)));
            }

            if (!string.IsNullOrWhiteSpace(catererFilter) && catererFilter != "All")
            {
                query = query.Where(m => m.CatererProfile.BrandName == catererFilter);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(m => m.BasePrice >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(m => m.BasePrice <= maxPrice.Value);
            }

            var filteredMenuItems = query.ToList();

            Dictionary<int, CatererDistanceInfo> distanceByCaterer =
                await BuildDistanceDictionaryAsync(filteredMenuItems, currentUser);

            bool hasAnySuccessfulDistance =
                distanceByCaterer.Values.Any(d => d.DistanceKm.HasValue);

            if (userHasLocation && hasAnySuccessfulDistance)
            {
                filteredMenuItems = filteredMenuItems
                    .Where(m =>
                        distanceByCaterer.TryGetValue(m.CatererProfileId, out var distanceInfo) &&
                        distanceInfo.DistanceKm.HasValue &&
                        Convert.ToDecimal(distanceInfo.DistanceKm.Value) <= userMaxDistanceKm)
                    .ToList();
            }

            var allMenuIds = filteredMenuItems
                .Select(m => m.MenuItemId)
                .ToList();

            var allCatererIds = filteredMenuItems
                .Select(m => m.CatererProfileId)
                .Distinct()
                .ToList();

            var allMenuRatingStats = _context.Ratings
                .Where(r => allMenuIds.Contains(r.MenuItemId))
                .GroupBy(r => r.MenuItemId)
                .Select(g => new RatingSortInfo
                {
                    Id = g.Key,
                    AverageRating = g.Average(r => (decimal)r.MenuRating),
                    Count = g.Count()
                })
                .ToDictionary(x => x.Id, x => x);

            var allCatererRatingStats = _context.Ratings
                .Where(r => allCatererIds.Contains(r.CatererProfileId))
                .GroupBy(r => r.CatererProfileId)
                .Select(g => new RatingSortInfo
                {
                    Id = g.Key,
                    AverageRating = g.Average(r => (decimal)r.CatererRating),
                    Count = g.Count()
                })
                .ToDictionary(x => x.Id, x => x);

            filteredMenuItems = ApplySorting(
                filteredMenuItems,
                sortOrder,
                distanceByCaterer,
                allMenuRatingStats,
                allCatererRatingStats);

            int totalItems = filteredMenuItems.Count;
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            if (page < 1)
            {
                page = 1;
            }

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var menuItemsForPage = filteredMenuItems
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var menuIds = menuItemsForPage
                .Select(m => m.MenuItemId)
                .ToList();

            var catererIds = menuItemsForPage
                .Select(m => m.CatererProfileId)
                .Distinct()
                .ToList();

            var menuRatingStats = allMenuRatingStats
                .Where(x => menuIds.Contains(x.Key))
                .ToDictionary(x => x.Key, x => x.Value);

            var catererRatingStats = allCatererRatingStats
                .Where(x => catererIds.Contains(x.Key))
                .ToDictionary(x => x.Key, x => x.Value);

            var menus = menuItemsForPage
                .Select(m =>
                {
                    menuRatingStats.TryGetValue(m.MenuItemId, out var menuRating);
                    catererRatingStats.TryGetValue(m.CatererProfileId, out var catererRating);
                    distanceByCaterer.TryGetValue(m.CatererProfileId, out var distanceInfo);

                    return new MenuListItemViewModel
                    {
                        MenuItemId = m.MenuItemId,
                        Name = m.Name,
                        Description = m.Description ?? string.Empty,
                        ImagePath = string.IsNullOrWhiteSpace(m.ImagePath)
                            ? "/images/no-photo.svg"
                            : m.ImagePath,
                        BasePrice = m.BasePrice,
                        MinimumOrderQuantity = m.MinimumOrderQuantity,
                        CatererProfileId = m.CatererProfileId,
                        CatererName = m.CatererProfile.BrandName,
                        CatererAddress = m.CatererProfile.Address ?? "Address not specified",
                        AverageMenuRating = menuRating?.AverageRating,
                        MenuRatingCount = menuRating?.Count ?? 0,
                        AverageCatererRating = catererRating?.AverageRating,
                        CatererRatingCount = catererRating?.Count ?? 0,
                        DistanceKm = distanceInfo?.DistanceKm,
                        DistanceText = distanceInfo?.DistanceText,
                        DurationText = distanceInfo?.DurationText
                    };
                })
                .ToList();

            var mapItems = filteredMenuItems
                .Take(100)
                .ToList();

            var mapMarkers = mapItems
                .Where(m =>
                    m.CatererProfile.Latitude.HasValue &&
                    m.CatererProfile.Longitude.HasValue)
                .Select(m =>
                {
                    distanceByCaterer.TryGetValue(m.CatererProfileId, out var distanceInfo);

                    return new MenuMapMarkerViewModel
                    {
                        MenuItemId = m.MenuItemId,
                        MenuItemName = m.Name,
                        CatererName = m.CatererProfile.BrandName,
                        Address = m.CatererProfile.Address ?? "Address not specified",
                        Latitude = Convert.ToDouble(m.CatererProfile.Latitude!.Value),
                        Longitude = Convert.ToDouble(m.CatererProfile.Longitude!.Value),
                        BasePrice = m.BasePrice,
                        MinimumOrderQuantity = m.MinimumOrderQuantity,
                        DetailsUrl = Url.Action("Details", "Menu", new { id = m.MenuItemId }) ?? $"/Menu/Details/{m.MenuItemId}",
                        DistanceKm = distanceInfo?.DistanceKm,
                        DistanceText = distanceInfo?.DistanceText,
                        DurationText = distanceInfo?.DurationText
                    };
                })
                .ToList();

            var catererNames = _context.MenuItems
                .Include(m => m.CatererProfile)
                .Where(m =>
                    m.IsAvailable == true &&
                    m.CatererProfile.IsApproved == true)
                .Select(m => m.CatererProfile.BrandName)
                .Distinct()
                .OrderBy(name => name)
                .ToList();

            var viewModel = new MenuIndexViewModel
            {
                SearchTerm = searchTerm,
                CatererFilter = catererFilter,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                SortOrder = string.IsNullOrWhiteSpace(sortOrder) ? "Newest" : sortOrder,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalItems = totalItems,
                PageSize = pageSize,
                CatererNames = catererNames,
                Menus = menus,
                MapMarkers = mapMarkers,
                GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"] ?? string.Empty,
                UserHasLocation = userHasLocation,
                UserAddress = currentUser?.Address ?? string.Empty,
                UserLatitude = userLatitude,
                UserLongitude = userLongitude,
                UserMaxDistanceKm = userMaxDistanceKm
            };

            return View(viewModel);
        }

        public IActionResult Details(int id)
        {
            var menuItem = _context.MenuItems
                .Include(m => m.CatererProfile)
                .Include(m => m.CustomizationGroups)
                    .ThenInclude(g => g.CustomizationOptions)
                .FirstOrDefault(m => m.MenuItemId == id && m.IsAvailable && m.CatererProfile.IsApproved);

            if (menuItem == null)
            {
                return NotFound();
            }

            ViewBag.AverageMenuRating = _context.Ratings
                .Where(r => r.MenuItemId == id)
                .Select(r => (decimal?)r.MenuRating)
                .Average();

            ViewBag.MenuRatingCount = _context.Ratings
                .Count(r => r.MenuItemId == id);

            ViewBag.AverageCatererRating = _context.Ratings
                .Where(r => r.CatererProfileId == menuItem.CatererProfileId)
                .Select(r => (decimal?)r.CatererRating)
                .Average();

            ViewBag.CatererRatingCount = _context.Ratings
                .Count(r => r.CatererProfileId == menuItem.CatererProfileId);

            ViewBag.RatingComments = _context.Ratings
                .Include(r => r.User)
                .Where(r =>
                    r.MenuItemId == id &&
                    r.Comment != null &&
                    r.Comment != "")
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new RatingCommentViewModel
                {
                    UserName = r.User.FullName,
                    MenuRating = r.MenuRating,
                    CatererRating = r.CatererRating,
                    Comment = r.Comment ?? string.Empty,
                    CreatedAt = r.CreatedAt
                })
                .ToList();

            foreach (var comment in (List<RatingCommentViewModel>)ViewBag.RatingComments)
            {
                comment.UserName = PublicName(comment.UserName);
            }

            return View(menuItem);
        }

        // Reviews are public, so only the initial of the family name is shown.
        private static string PublicName(string fullName)
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            return parts.Length < 2 ? fullName : $"{string.Join(' ', parts[..^1])} {parts[^1][0]}.";
        }

        private async Task<Dictionary<int, CatererDistanceInfo>> BuildDistanceDictionaryAsync(
            List<MenuItem> menuItems,
            User? currentUser)
        {
            var result = new Dictionary<int, CatererDistanceInfo>();

            if (currentUser == null ||
                !currentUser.Latitude.HasValue ||
                !currentUser.Longitude.HasValue)
            {
                return result;
            }

            string apiKey = _configuration["GoogleMaps:ApiKey"] ?? string.Empty;

            if (string.IsNullOrWhiteSpace(apiKey) ||
                apiKey == "YOUR_GOOGLE_MAPS_API_KEY")
            {
                return result;
            }

            var caterers = menuItems
                .Select(m => m.CatererProfile)
                .Where(c =>
                    c.Latitude.HasValue &&
                    c.Longitude.HasValue)
                .GroupBy(c => c.CatererProfileId)
                .Select(g => g.First())
                .ToList();

            foreach (var caterer in caterers)
            {
                var distance = await _googleMapsService.GetDrivingDistanceAsync(
                    currentUser.Latitude.Value,
                    currentUser.Longitude.Value,
                    caterer.Latitude!.Value,
                    caterer.Longitude!.Value);

                if (distance.Success && distance.DistanceKm.HasValue)
                {
                    result[caterer.CatererProfileId] = new CatererDistanceInfo
                    {
                        DistanceKm = distance.DistanceKm.Value,
                        DistanceText = distance.DistanceText ?? $"{distance.DistanceKm.Value:0.0} km",
                        DurationText = distance.DurationText ?? string.Empty
                    };
                }
                else
                {
                    result[caterer.CatererProfileId] = new CatererDistanceInfo
                    {
                        DistanceKm = null,
                        DistanceText = null,
                        DurationText = null
                    };
                }
            }

            return result;
        }

        private static List<MenuItem> ApplySorting(
            List<MenuItem> menuItems,
            string sortOrder,
            Dictionary<int, CatererDistanceInfo> distanceByCaterer,
            Dictionary<int, RatingSortInfo> menuRatingStats,
            Dictionary<int, RatingSortInfo> catererRatingStats)
        {
            string normalizedSortOrder = string.IsNullOrWhiteSpace(sortOrder)
                ? "Newest"
                : sortOrder;

            if (normalizedSortOrder == "Closest")
            {
                return menuItems
                    .OrderBy(m => GetDistanceSortValue(m.CatererProfileId, distanceByCaterer))
                    .ThenBy(m => m.BasePrice)
                    .ThenBy(m => m.Name)
                    .ToList();
            }

            if (normalizedSortOrder == "Farthest")
            {
                return menuItems
                    .OrderBy(m => HasDistance(m.CatererProfileId, distanceByCaterer) ? 0 : 1)
                    .ThenByDescending(m => GetDistanceSortValueForDescending(m.CatererProfileId, distanceByCaterer))
                    .ThenBy(m => m.Name)
                    .ToList();
            }

            if (normalizedSortOrder == "PriceLowHigh")
            {
                return menuItems
                    .OrderBy(m => m.BasePrice)
                    .ThenBy(m => m.Name)
                    .ToList();
            }

            if (normalizedSortOrder == "PriceHighLow")
            {
                return menuItems
                    .OrderByDescending(m => m.BasePrice)
                    .ThenBy(m => m.Name)
                    .ToList();
            }

            if (normalizedSortOrder == "RatingHighLow")
            {
                return menuItems
                    .OrderByDescending(m => GetMenuRatingSortValue(m.MenuItemId, menuRatingStats))
                    .ThenByDescending(m => GetCatererRatingSortValue(m.CatererProfileId, catererRatingStats))
                    .ThenByDescending(m => m.MenuItemId)
                    .ToList();
            }

            return menuItems
                .OrderByDescending(m => m.MenuItemId)
                .ToList();
        }

        private static double GetDistanceSortValue(
            int catererProfileId,
            Dictionary<int, CatererDistanceInfo> distanceByCaterer)
        {
            if (distanceByCaterer.TryGetValue(catererProfileId, out var distanceInfo) &&
                distanceInfo.DistanceKm.HasValue)
            {
                return distanceInfo.DistanceKm.Value;
            }

            return double.MaxValue;
        }

        private static double GetDistanceSortValueForDescending(
            int catererProfileId,
            Dictionary<int, CatererDistanceInfo> distanceByCaterer)
        {
            if (distanceByCaterer.TryGetValue(catererProfileId, out var distanceInfo) &&
                distanceInfo.DistanceKm.HasValue)
            {
                return distanceInfo.DistanceKm.Value;
            }

            return double.MinValue;
        }

        private static bool HasDistance(
            int catererProfileId,
            Dictionary<int, CatererDistanceInfo> distanceByCaterer)
        {
            return distanceByCaterer.TryGetValue(catererProfileId, out var distanceInfo) &&
                   distanceInfo.DistanceKm.HasValue;
        }

        private static decimal GetMenuRatingSortValue(
            int menuItemId,
            Dictionary<int, RatingSortInfo> menuRatingStats)
        {
            if (menuRatingStats.TryGetValue(menuItemId, out var rating))
            {
                return rating.AverageRating;
            }

            return 0m;
        }

        private static decimal GetCatererRatingSortValue(
            int catererProfileId,
            Dictionary<int, RatingSortInfo> catererRatingStats)
        {
            if (catererRatingStats.TryGetValue(catererProfileId, out var rating))
            {
                return rating.AverageRating;
            }

            return 0m;
        }

        private User? GetCurrentUser()
        {
            string? userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdValue, out int userId))
            {
                return null;
            }

            return _context.Users.FirstOrDefault(u => u.UserId == userId);
        }

        private sealed class CatererDistanceInfo
        {
            public double? DistanceKm { get; set; }

            public string? DistanceText { get; set; }

            public string? DurationText { get; set; }
        }

        private sealed class RatingSortInfo
        {
            public int Id { get; set; }

            public decimal AverageRating { get; set; }

            public int Count { get; set; }
        }
    }
}
