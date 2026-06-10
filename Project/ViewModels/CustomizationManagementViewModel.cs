using Project.Models;

namespace Project.ViewModels
{
    public class CustomizationManagementViewModel
    {
        public int MenuItemId { get; set; }

        public string MenuItemName { get; set; } = string.Empty;

        public List<CustomizationGroup> CustomizationGroups { get; set; } = new List<CustomizationGroup>();
    }
}