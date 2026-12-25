using Project.Models;
using Project.ViewModels;

namespace Project.Services
{
    /// <summary>The one place a package is checked and priced.</summary>
    public static class PackagePricing
    {
        public const int MaxGuests = 10_000;

        // The largest amount a decimal(10,2) column holds.
        public const decimal MaxAmount = 99_999_999.99m;

        public static bool IsOrderable(MenuItem menu) =>
            menu.IsAvailable && menu.CatererProfile.IsApproved;

        /// <summary>
        /// Needs the menu's caterer, groups and options loaded. Selections map an option id to its portions;
        /// the number is ignored for groups that apply to all guests.
        /// </summary>
        public static CartItemViewModel Price(MenuItem menu, int guests, IReadOnlyDictionary<int, int> selections)
        {
            var chosen = menu.CustomizationGroups
                .OrderBy(g => g.GroupName)
                .SelectMany(group => group.CustomizationOptions
                    .Where(o => o.IsAvailable && selections.ContainsKey(o.CustomizationOptionId))
                    .OrderBy(o => o.OptionName)
                    .Select(option =>
                    {
                        int quantity = group.AppliesToAllGuests
                            ? guests
                            : selections[option.CustomizationOptionId];

                        return new CartSelectedOptionViewModel
                        {
                            CustomizationGroupId = group.CustomizationGroupId,
                            CustomizationOptionId = option.CustomizationOptionId,
                            GroupName = group.GroupName,
                            OptionName = option.OptionName,
                            Allergens = option.Allergens,
                            PriceChange = option.PriceChange,
                            Quantity = quantity,
                            LineTotal = option.PriceChange * quantity
                        };
                    }))
                .ToList();

            decimal baseTotal = menu.BasePrice * guests;
            decimal customizationTotal = chosen.Sum(o => o.LineTotal);
            decimal subtotal = baseTotal + customizationTotal;

            return new CartItemViewModel
            {
                MenuItemId = menu.MenuItemId,
                CatererProfileId = menu.CatererProfileId,
                MenuItemName = menu.Name,
                Description = menu.Description,
                ImagePath = string.IsNullOrWhiteSpace(menu.ImagePath)
                    ? "/images/no-photo.svg"
                    : menu.ImagePath,
                CatererName = menu.CatererProfile.BrandName,
                Quantity = guests,
                MinimumOrderQuantity = menu.MinimumOrderQuantity,
                BasePrice = menu.BasePrice,
                BaseTotal = baseTotal,
                CustomizationTotal = customizationTotal,
                UnitPrice = guests > 0 ? decimal.Round(subtotal / guests, 2) : menu.BasePrice,
                Subtotal = subtotal,
                SelectedOptionDetails = chosen,
                Problem = FindProblem(menu, guests, selections, chosen.Count, subtotal)
            };
        }

        private static string? FindProblem(
            MenuItem menu,
            int guests,
            IReadOnlyDictionary<int, int> selections,
            int found,
            decimal subtotal)
        {
            if (!IsOrderable(menu))
            {
                return "This package is no longer available.";
            }

            if (guests < menu.MinimumOrderQuantity)
            {
                return $"Minimum guest count for this package is {menu.MinimumOrderQuantity}.";
            }

            if (guests > MaxGuests)
            {
                return $"An order can have at most {MaxGuests} guests.";
            }

            if (found != selections.Count)
            {
                return "A selected option is no longer available.";
            }

            if (subtotal > MaxAmount)
            {
                return "This order is too large.";
            }

            return menu.CustomizationGroups
                .OrderBy(g => g.DisplayOrder)
                .Select(g => CheckGroup(g, guests, selections))
                .FirstOrDefault(problem => problem != null);
        }

        private static string? CheckGroup(CustomizationGroup group, int guests, IReadOnlyDictionary<int, int> selections)
        {
            var portions = group.CustomizationOptions
                .Where(o => selections.ContainsKey(o.CustomizationOptionId))
                .Select(o => selections[o.CustomizationOptionId])
                .ToList();

            if (portions.Count == 0)
            {
                return group.IsRequired ? $"Please choose an option for {group.GroupName}." : null;
            }

            if (portions.Count < group.MinSelection)
            {
                return $"Please choose at least {group.MinSelection} option(s) for {group.GroupName}.";
            }

            if (portions.Count > group.MaxSelection)
            {
                return $"Please choose at most {group.MaxSelection} option(s) for {group.GroupName}.";
            }

            long total = portions.Sum(p => (long)p);

            if (!group.AppliesToAllGuests && (portions.Any(p => p < 1) || total != guests))
            {
                return $"{group.GroupName} portions must add up to {guests} guests. They add up to {total}.";
            }

            return null;
        }
    }
}
