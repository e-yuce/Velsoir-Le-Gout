using Project.Models;

namespace Project.Services
{
    /// <summary>What a caterer or admin may save for a package's option groups.</summary>
    public static class MenuRules
    {
        private const int MaxNameLength = 150;
        private const decimal MaxOptionPrice = 100_000m;

        public static string? CheckGroupName(string? name) =>
            string.IsNullOrWhiteSpace(name) ? "Group name is required."
            : name.Trim().Length > MaxNameLength ? $"Group name can be at most {MaxNameLength} characters."
            : null;

        public static string? CheckOption(string? name, decimal price) =>
            string.IsNullOrWhiteSpace(name) ? "Option name is required."
            : name.Trim().Length > MaxNameLength ? $"Option name can be at most {MaxNameLength} characters."
            : price < 0 || price > MaxOptionPrice ? $"Extra price must be between 0 and {MaxOptionPrice:0} TL."
            : null;

        public static CustomizationGroup NewGroup(
            int menuItemId,
            string groupName,
            string selectionType,
            bool isRequired,
            int minSelection,
            int maxSelection,
            bool appliesToAllGuests,
            int displayOrder)
        {
            if (selectionType != "Multiple")
            {
                selectionType = "Single";
                minSelection = isRequired ? 1 : 0;
                maxSelection = 1;
            }

            maxSelection = Math.Max(maxSelection, 1);

            return new CustomizationGroup
            {
                MenuItemId = menuItemId,
                GroupName = groupName.Trim(),
                SelectionType = selectionType,
                IsRequired = isRequired,
                MinSelection = Math.Clamp(minSelection, 0, maxSelection),
                MaxSelection = maxSelection,
                AppliesToAllGuests = appliesToAllGuests,
                DisplayOrder = displayOrder
            };
        }
    }
}
