using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Project.Data;
using Project.Models;
using Project.Services;

namespace Velsoir.Tests;

public class SchemaTests
{
    [Fact]
    public async Task Migrations_build_the_whole_schema_on_an_empty_database()
    {
        await using var app = new App();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();
        App.EnsureThrowaway(db);

        await db.Database.MigrateAsync();

        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(0, await db.CatererNotifications.CountAsync());
        Assert.Equal(0, await db.CustomizationOptions.CountAsync());
    }

    [Fact]
    public async Task A_database_from_before_bookings_can_be_upgraded()
    {
        await using var app = new App();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();
        App.EnsureThrowaway(db);
        await db.GetService<IMigrator>().MigrateAsync("InitialCreate");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT Roles (Name) VALUES ('User');
            INSERT Users (FullName, Email, PasswordHash, RoleId) VALUES ('Old Kitchen', 'old@test.local', 'x', 1);
            INSERT CatererProfiles (UserId, BrandName) VALUES (1, 'Old Kitchen');
            INSERT Orders (UserId, CatererProfileId, RoomToken, TotalPrice, OrderStatus, PaymentStatus, CreatedAt)
            VALUES (1, 1, 'x', 100, 'Completed', 'Paid', '2026-05-01T10:00:00');
            """);

        await db.Database.MigrateAsync();

        var caterer = await db.CatererProfiles.SingleAsync();
        var order = await db.Orders.SingleAsync();
        Assert.Equal((2, 3), (caterer.MaxEventsPerDay, caterer.LeadTimeDays));
        Assert.Empty(caterer.ServedDistricts);
        Assert.Equal(OrderStatus.Completed, order.OrderStatus);
        Assert.Equal(order.CreatedAt, order.EventAt);

        var payment = await db.Payments.SingleAsync();
        Assert.Equal((order.PaymentId, 100m, order.CreatedAt), (payment.PaymentId, payment.Amount, payment.PaidAt));

        var user = await db.Users.SingleAsync();
        Assert.True(user.EmailConfirmed);
        Assert.NotEqual(Guid.Empty, user.SecurityStamp);
    }

    [Fact]
    public async Task Orders_from_before_payments_keep_what_was_paid_and_given_back()
    {
        await using var app = new App();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();
        App.EnsureThrowaway(db);
        await db.GetService<IMigrator>().MigrateAsync("AccountSecurity");
        // The first order is deleted, so order numbers do not simply start at 1.
        await db.Database.ExecuteSqlRawAsync("""
            INSERT Roles (Name) VALUES ('User');
            INSERT Users (FullName, Email, PasswordHash, RoleId, EmailConfirmed, SecurityStamp)
            VALUES ('Old Kitchen', 'old@test.local', 'x', 1, 1, NEWID());
            INSERT CatererProfiles (UserId, BrandName, ServedDistricts) VALUES (1, 'Old Kitchen', '[]');
            INSERT Orders (UserId, CatererProfileId, RoomToken, TotalPrice, OrderStatus, PaymentStatus, CreatedAt,
                EventAt, EventDistrict, EventAddress, ContactName, ContactPhone)
            VALUES
                (1, 1, 'a', 50, 'Completed', 'Paid', '2026-05-01', '2026-06-01', '', '', '', ''),
                (1, 1, 'b', 100, 'Completed', 'Paid', '2026-05-02', '2026-06-01', '', '', '', ''),
                (1, 1, 'c', 200, 'Cancelled', 'Refunded', '2026-05-03', '2026-06-01', '', '', '', '');
            DELETE Orders WHERE TotalPrice = 50;
            """);

        await db.Database.MigrateAsync();

        var orders = await db.Orders.Include(o => o.Payment).Include(o => o.Refund).OrderBy(o => o.TotalPrice).ToListAsync();
        Assert.Equal([100m, 200m], orders.Select(o => o.Payment.Amount));
        Assert.All(orders, o => Assert.Equal(o.CreatedAt, o.Payment.PaidAt));
        Assert.Equal([null, 200m], orders.Select(o => o.Refund?.Amount));

        // New payments must not collide with the numbers used above.
        db.Payments.Add(new Payment { CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }
}

public class DatabaseRuleTests : AppTest
{
    [Fact]
    public async Task A_description_the_form_accepts_can_be_saved()
    {
        var caterer = await App.SignInAsync(World.CatererA.User.Email);

        var response = await caterer.PostAsync("/Caterer/CreateMenu",
            ("Name", "Long Story Menu"),
            ("BasePrice", 100),
            ("MinimumOrderQuantity", 10),
            ("Description", new string('a', 700)),
            ("IsAvailable", "true"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(700, await App.DbAsync(db => db.MenuItems
            .Where(m => m.Name == "Long Story Menu")
            .Select(m => m.Description!.Length)
            .SingleAsync()));
    }

    [Theory]
    [InlineData("UPDATE MenuItems SET BasePrice = 0")]
    [InlineData("UPDATE MenuItems SET MinimumOrderQuantity = 0")]
    [InlineData("UPDATE CustomizationOptions SET PriceChange = -1")]
    [InlineData("UPDATE CustomizationGroups SET MinSelection = 5, MaxSelection = 2")]
    public async Task The_database_itself_refuses_impossible_values(string sql)
    {
        await Assert.ThrowsAsync<SqlException>(() => App.DbAsync(db => db.Database.ExecuteSqlRawAsync(sql)));
    }
}

/// <summary>What someone sees after cloning the project and starting it.</summary>
public class SampleDataTests : IAsyncLifetime
{
    private readonly App _app = new();

    public async ValueTask InitializeAsync()
    {
        using var scope = _app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelsoirLeGoutContext>();
        App.EnsureThrowaway(db);

        await db.Database.MigrateAsync();
        await SampleData.AddAsync(db);
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    [Fact]
    public async Task Adding_it_twice_changes_nothing()
    {
        var before = await CountAsync();
        await _app.DbAsync(async db =>
        {
            await SampleData.AddAsync(db);
            return true;
        });

        Assert.Equal((11, 169, 165), before);
        Assert.Equal(before, await CountAsync());
    }

    [Fact]
    public async Task Every_package_can_be_ordered_with_its_default_options()
    {
        var menus = await _app.DbAsync(db => db.MenuItems
            .Include(m => m.CatererProfile)
            .Include(m => m.CustomizationGroups).ThenInclude(g => g.CustomizationOptions)
            .ToListAsync());

        Assert.All(menus, menu =>
        {
            Assert.Equal(6, menu.CustomizationGroups.Count);

            var defaults = menu.CustomizationGroups
                .SelectMany(g => g.CustomizationOptions)
                .Where(o => o.IsDefault)
                .ToDictionary(o => o.CustomizationOptionId, _ => menu.MinimumOrderQuantity);

            Assert.Null(PackagePricing.Price(menu, menu.MinimumOrderQuantity, defaults).Problem);
        });
    }

    [Fact]
    public async Task The_demo_customer_has_orders_at_different_stages()
    {
        var orders = await _app.DbAsync(db => db.Orders
            .Include(o => o.StatusChanges)
            .Where(o => o.User.Email == SampleData.CustomerEmail)
            .ToListAsync());

        Assert.Equal(
            [OrderStatus.AwaitingCaterer, OrderStatus.Confirmed, OrderStatus.Delivered, OrderStatus.Declined],
            orders.Select(o => o.OrderStatus).Order());
        Assert.All(orders, order =>
        {
            var history = order.StatusChanges.OrderBy(c => c.OrderStatusChangeId).ToList();
            Assert.Null(history[0].FromStatus);
            Assert.Equal(history.SkipLast(1).Select(c => (OrderStatus?)c.ToStatus), history.Skip(1).Select(c => c.FromStatus));
            Assert.Equal(order.OrderStatus, history[^1].ToStatus);
            Assert.Equal(history.Select(c => c.ChangedAt).Order(), history.Select(c => c.ChangedAt));
            Assert.True(history[^1].ChangedAt <= DateTime.UtcNow);
        });
    }

    [Fact]
    public async Task Every_page_loads_for_a_visitor()
    {
        var visitor = _app.Browser();

        await AssertLoadsAsync(visitor, "/", "/Account/Login", "/Account/Register", "/Account/AccessDenied",
            "/Account/ForgotPassword", "/Account/ResetPassword?token=wrong", "/Account/ConfirmEmail?token=wrong");
    }

    [Fact]
    public async Task Every_page_loads_for_a_customer()
    {
        var customer = await _app.SignInAsync(SampleData.CustomerEmail, SampleData.CustomerPassword);
        var (menuId, orderId, orderItemId) = await PlaceOrderAsync(customer);
        int paymentId = await _app.DbAsync(db => db.Orders.Where(o => o.OrderId == orderId).Select(o => o.PaymentId).SingleAsync());
        // Only a completed order can be reviewed.
        await _app.DbAsync(db => db.Orders.Where(o => o.OrderId == orderId)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.OrderStatus, OrderStatus.Completed)));

        await AssertLoadsAsync(customer,
            "/", "/Menu", $"/Menu/Details/{menuId}", "/Cart", "/Orders/MyOrders", "/User/Location", "/Profile/EditUser",
            $"/Payment/Result/{paymentId}", $"/Ratings/Create?orderItemId={orderItemId}", $"/LiveCall/Room?orderId={orderId}",
            $"/Documents/Receipt?orderId={orderId}", $"/Documents/Agreement?orderId={orderId}");
    }

    [Fact]
    public async Task Every_page_loads_for_a_caterer()
    {
        var caterer = await _app.SignInAsync(SampleData.CatererEmail, SampleData.CatererPassword);
        var (menuId, orderId) = await _app.DbAsync(db => db.OrderItems
            .Where(i => i.Order.CatererProfile.User.Email == SampleData.CatererEmail && i.Order.OrderStatus == OrderStatus.Confirmed)
            .Select(i => new ValueTuple<int, int>(i.MenuItemId, i.OrderId))
            .FirstAsync());

        await AssertLoadsAsync(caterer,
            "/", "/Caterer/Dashboard", "/Caterer/MyMenus", "/Caterer/CreateMenu", "/Availability", $"/Caterer/EditMenu/{menuId}",
            $"/Caterer/ManageCustomizations/{menuId}", "/CatererOrders", "/Profile/EditCaterer",
            $"/LiveCall/Room?orderId={orderId}", $"/Documents/Receipt?orderId={orderId}", $"/Documents/Agreement?orderId={orderId}");
    }

    [Fact]
    public async Task Every_page_loads_for_an_admin()
    {
        var admin = await _app.SignInAsync(SampleData.AdminEmail, SampleData.AdminPassword);
        int menuId = await _app.DbAsync(db => db.MenuItems.Select(m => m.MenuItemId).FirstAsync());

        await AssertLoadsAsync(admin,
            "/Admin", "/Admin/Caterers", "/Admin/Menus", "/Admin/Orders", "/Admin/Logs", $"/Admin/EditMenu/{menuId}",
            $"/Admin/ManageCustomizations/{menuId}");
    }

    private async Task<(int MenuId, int OrderId, int OrderItemId)> PlaceOrderAsync(HttpClient customer)
    {
        var menu = await _app.DbAsync(db => db.MenuItems
            .Include(m => m.CustomizationGroups).ThenInclude(g => g.CustomizationOptions)
            .FirstAsync());

        var fields = new List<(string, object)>
        {
            ("menuItemId", menu.MenuItemId),
            ("quantity", menu.MinimumOrderQuantity)
        };

        foreach (var group in menu.CustomizationGroups)
        {
            int optionId = group.CustomizationOptions.Single(o => o.IsDefault).CustomizationOptionId;
            fields.Add(group.AppliesToAllGuests
                ? ("selectedCustomizationOptionIds", optionId)
                : ($"optionQuantities[{optionId}]", menu.MinimumOrderQuantity));
        }

        await customer.PostAsync("/Cart/Add", [.. fields]);
        await AssertLoadsAsync(customer, "/Cart", "/Payment/Checkout");
        await customer.CheckoutAsync();

        var item = await _app.DbAsync(db => db.OrderItems
            .Where(i => i.Order.User.Email == SampleData.CustomerEmail)
            .OrderByDescending(i => i.OrderId)
            .FirstAsync());
        return (menu.MenuItemId, item.OrderId, item.OrderItemId);
    }

    private Task<(int, int, int)> CountAsync() => _app.DbAsync(async db => (
        await db.CatererProfiles.CountAsync(),
        await db.Orders.CountAsync(),
        await db.Ratings.CountAsync()));

    private async Task AssertLoadsAsync(HttpClient client, params string[] pages)
    {
        // The app under test has an empty web folder, so look in the one that ships.
        string webFiles = Path.Join(_app.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath, "wwwroot");
        var checkedFiles = new HashSet<string>();

        foreach (string page in pages)
        {
            var response = await client.GetAsync(page);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{page} returned {(int)response.StatusCode}");

            if (response.Content.Headers.ContentType?.MediaType != "text/html")
            {
                continue;
            }

            string html = await response.Content.ReadAsStringAsync();

            foreach (Match match in LocalFile.Matches(html))
            {
                string file = match.Groups[1].Value;

                if (checkedFiles.Add(file))
                {
                    Assert.True(File.Exists(Path.Join(webFiles, file)), $"{page} uses {file}, which does not exist");
                }
            }
        }

        Assert.NotEmpty(checkedFiles);
    }

    // Images, scripts, stylesheets and fallback images, but not links to other pages.
    private static readonly Regex LocalFile = new(@"['""(](/[\w\-./]+\.(?:css|js|png|jpe?g|webp|svg|ico))\b");
}
