using Project.Models;

namespace Project.ViewModels
{
    public class HomeIndexViewModel
    {
        public List<MenuItem> FeaturedMenus { get; set; } = new List<MenuItem>();
    }
}