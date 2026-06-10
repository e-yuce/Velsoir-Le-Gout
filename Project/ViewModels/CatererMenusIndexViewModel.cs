using Project.Models;

namespace Project.ViewModels
{
    public class CatererMenusIndexViewModel
    {
        public string? SearchTerm { get; set; }

        public string AvailabilityFilter { get; set; } = "All";

        public int CurrentPage { get; set; }

        public int TotalPages { get; set; }

        public int TotalItems { get; set; }

        public int PageSize { get; set; }

        public List<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    }
}