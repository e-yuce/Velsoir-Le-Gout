namespace Project.ViewModels
{
    public class MenuIndexViewModel
    {
        public string? SearchTerm { get; set; }

        public string CatererFilter { get; set; } = "All";

        public decimal? MinPrice { get; set; }

        public decimal? MaxPrice { get; set; }

        public string SortOrder { get; set; } = "Newest";

        public int CurrentPage { get; set; }

        public int TotalPages { get; set; }

        public int TotalItems { get; set; }

        public int PageSize { get; set; }

        public List<string> CatererNames { get; set; } = new List<string>();

        public List<MenuListItemViewModel> Menus { get; set; } = new List<MenuListItemViewModel>();

        public List<MenuMapMarkerViewModel> MapMarkers { get; set; } = new List<MenuMapMarkerViewModel>();

        public string GoogleMapsApiKey { get; set; } = string.Empty;

        public bool UserHasLocation { get; set; }

        public string UserAddress { get; set; } = string.Empty;

        public double? UserLatitude { get; set; }

        public double? UserLongitude { get; set; }

        public decimal UserMaxDistanceKm { get; set; }
    }

    public class MenuListItemViewModel
    {
        public int MenuItemId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string ImagePath { get; set; } = string.Empty;

        public decimal BasePrice { get; set; }

        public int MinimumOrderQuantity { get; set; }

        public int CatererProfileId { get; set; }

        public string CatererName { get; set; } = string.Empty;

        public string CatererAddress { get; set; } = string.Empty;

        public decimal? AverageMenuRating { get; set; }

        public int MenuRatingCount { get; set; }

        public decimal? AverageCatererRating { get; set; }

        public int CatererRatingCount { get; set; }

        public double? DistanceKm { get; set; }

        public string? DistanceText { get; set; }

        public string? DurationText { get; set; }
    }

    public class MenuMapMarkerViewModel
    {
        public int MenuItemId { get; set; }

        public string MenuItemName { get; set; } = string.Empty;

        public string CatererName { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public decimal BasePrice { get; set; }

        public int MinimumOrderQuantity { get; set; }

        public string DetailsUrl { get; set; } = string.Empty;

        public double? DistanceKm { get; set; }

        public string? DistanceText { get; set; }

        public string? DurationText { get; set; }
    }
}