using Project.Models;

namespace Project.ViewModels
{
    public class AdminMenusIndexViewModel
    {
        public string? SearchTerm { get; set; }

        public string CatererFilter { get; set; } = "All";

        public string AvailabilityFilter { get; set; } = "All";

        public int CurrentPage { get; set; }

        public int TotalPages { get; set; }

        public int TotalItems { get; set; }

        public int PageSize { get; set; }

        public List<string> CatererNames { get; set; } = new List<string>();

        public List<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    }
}