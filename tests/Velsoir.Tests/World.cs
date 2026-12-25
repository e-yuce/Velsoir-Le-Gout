using Microsoft.AspNetCore.Identity;
using Project.Models;

namespace Velsoir.Tests;

/// <summary>Invented data: two approved caterers, one pending, two customers and an admin.</summary>
public sealed class World
{
    public const string Password = "Test-Passw0rd!";

    public required User Admin { get; init; }
    public required User Customer { get; init; }
    public required User OtherCustomer { get; init; }

    public required CatererProfile CatererA { get; init; }
    public required CatererProfile CatererB { get; init; }
    public required CatererProfile Pending { get; init; }

    /// <summary>100 per guest, minimum 10 guests. Owned by caterer A.</summary>
    public required MenuItem Alpha { get; init; }
    /// <summary>200 per guest, minimum 10 guests. Owned by caterer B.</summary>
    public required MenuItem Beta { get; init; }
    public required MenuItem PendingMenu { get; init; }

    public required CustomizationOption Chicken { get; init; }
    public required CustomizationOption Fish { get; init; }
    public required CustomizationOption Salad { get; init; }
    public required CustomizationOption Lamb { get; init; }

    public static async Task<World> SeedAsync(VelsoirLeGoutContext db)
    {
        var admin = new Role { Name = "Admin" };
        var caterer = new Role { Name = "Caterer" };
        var user = new Role { Name = "User" };

        User Account(string email, string name, Role role)
        {
            var account = new User { Email = email, FullName = name, Role = role, IsActive = true, EmailConfirmed = true };
            account.PasswordHash = new PasswordHasher<User>().HashPassword(account, Password);
            db.Users.Add(account);
            return account;
        }

        CatererProfile Profile(string email, string brand, bool approved)
        {
            var profile = new CatererProfile
            {
                User = Account(email, brand, caterer),
                BrandName = brand,
                IsApproved = approved
            };
            db.CatererProfiles.Add(profile);
            return profile;
        }

        MenuItem Menu(CatererProfile owner, string name, decimal price)
        {
            var menu = new MenuItem
            {
                CatererProfile = owner,
                Name = name,
                Description = $"{name} description",
                BasePrice = price,
                MinimumOrderQuantity = 10,
                ImagePath = "/images/placeholder.svg",
                IsAvailable = true
            };
            db.MenuItems.Add(menu);
            return menu;
        }

        CustomizationGroup Group(MenuItem menu, string name, bool required, int max) => new()
        {
            MenuItem = menu,
            GroupName = name,
            SelectionType = "Multiple",
            IsRequired = required,
            MinSelection = required ? 1 : 0,
            MaxSelection = max
        };

        CustomizationOption Option(CustomizationGroup group, string name, decimal price)
        {
            var option = new CustomizationOption
            {
                CustomizationGroup = group,
                OptionName = name,
                PriceChange = price,
                IsAvailable = true
            };
            db.CustomizationOptions.Add(option);
            return option;
        }

        var customer = Account("customer@test.local", "Deniz Yilmaz", user);
        var other = Account("other@test.local", "Mert Kaya", user);
        var boss = Account("admin@test.local", "Test Admin", admin);

        var a = Profile("a@test.local", "Alpha Kitchen", approved: true);
        var b = Profile("b@test.local", "Beta Kitchen", approved: true);
        var pending = Profile("pending@test.local", "Pending Kitchen", approved: false);

        var alpha = Menu(a, "Alpha Feast", 100);
        var beta = Menu(b, "Beta Banquet", 200);
        var pendingMenu = Menu(pending, "Pending Platter", 50);

        var main = Group(alpha, "Main Course", required: true, max: 2);
        var side = Group(alpha, "Side Dish", required: false, max: 2);
        side.AppliesToAllGuests = true;
        var betaMain = Group(beta, "Main Course", required: true, max: 2);

        var world = new World
        {
            Admin = boss,
            Customer = customer,
            OtherCustomer = other,
            CatererA = a,
            CatererB = b,
            Pending = pending,
            Alpha = alpha,
            Beta = beta,
            PendingMenu = pendingMenu,
            Chicken = Option(main, "Chicken", 0),
            Fish = Option(main, "Fish", 20),
            Salad = Option(side, "Salad", 10),
            Lamb = Option(betaMain, "Lamb", 0)
        };

        await db.SaveChangesAsync();
        return world;
    }
}
