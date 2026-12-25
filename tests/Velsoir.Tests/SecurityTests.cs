using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Velsoir.Tests;

public class SecurityTests : AppTest
{
    [Fact]
    public async Task Old_room_links_are_hidden_in_log_results_and_search()
    {
        const string token = "example-private-room-token";
        await App.DbAsync(async db =>
        {
            db.SystemLogs.Add(new SystemLog
            {
                EventType = "LiveCallOpened", CreatedAt = DateTime.UtcNow,
                Message = $"Live call room opened for order #1. Room: velsoir-order-1-{token}. Role: User."
            });
            return await db.SaveChangesAsync();
        });
        var admin = await App.SignInAsync(World.Admin.Email);
        string logs = await admin.GetStringAsync("/Admin/Logs?eventType=LiveCallOpened");
        Assert.Contains("order #1", logs);
        Assert.DoesNotContain(token, logs);
        Assert.Contains("No logs found", await admin.GetStringAsync($"/Admin/Logs?searchTerm={token}"));
    }

    [Fact]
    public async Task Opening_a_call_does_not_copy_its_room_token_into_the_activity_log()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.CheckoutAsync();
        var order = await App.DbAsync(db => db.Orders.SingleAsync());
        var page = await customer.GetStringAsync($"/LiveCall/Room?orderId={order.OrderId}");
        Assert.Contains(order.RoomToken, page);
        var message = await App.DbAsync(db => db.SystemLogs.Where(l => l.EventType == "LiveCallOpened")
            .Select(l => l.Message).SingleAsync());
        Assert.Contains($"order #{order.OrderId}", message);
        Assert.DoesNotContain(order.RoomToken, message);
    }

    [Fact]
    public async Task Room_name_cannot_be_computed_from_the_public_source_code()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.CheckoutAsync();
        int orderId = await App.DbAsync(db => db.Orders.Select(o => o.OrderId).SingleAsync());

        string page = await customer.GetStringAsync($"/LiveCall/Room?orderId={orderId}");

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"VelsoirLeGout-Order-{orderId}-VelsoirLocalDevelopmentSecretChangeMe"));
        string guess = $"velsoir-order-{orderId}-{Convert.ToHexString(hash).ToLowerInvariant()[..12]}";

        Assert.Contains("velsoir-", page);
        Assert.DoesNotContain(guess, page);
    }

    [Fact]
    public async Task A_forged_cart_cookie_is_ignored()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        string forged = Uri.EscapeDataString(
            $$$"""[{"CartItemId":"x","MenuItemId":{{{World.Alpha.MenuItemId}}},"Quantity":500,"SelectedCustomizationOptionIds":[{{{World.Lamb.CustomizationOptionId}}}],"CustomizationOptionQuantities":{}}]""");

        var request = new HttpRequestMessage(HttpMethod.Get, "/Cart");
        var signedIn = await customer.GetAsync("/Cart");
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
        request.Headers.Add("Cookie", $"VelsoirCart={forged}; Velsoir.Language=en");

        string page = await (await customer.SendAsync(request)).Content.ReadAsStringAsync();

        Assert.Contains("Your cart is empty", page);
    }

    [Fact]
    public async Task Rotating_forwarded_headers_does_not_escape_the_login_lockout()
    {
        var attacker = App.Browser();

        for (int i = 0; i < 6; i++)
        {
            attacker.DefaultRequestHeaders.Remove("X-Forwarded-For");
            attacker.DefaultRequestHeaders.Add("X-Forwarded-For", $"198.51.100.{i}");
            await attacker.PostAsync("/Account/Login", ("Email", World.Admin.Email), ("Password", "wrong"));
        }

        attacker.DefaultRequestHeaders.Remove("X-Forwarded-For");
        attacker.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.200");
        var response = await attacker.PostAsync("/Account/Login",
            ("Email", World.Admin.Email), ("Password", World.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Too many failed login attempts", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task An_unsalted_sha256_password_hash_is_not_accepted()
    {
        string legacy = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes("admin123")));
        await App.DbAsync(db => db.Users
            .Where(u => u.UserId == World.Admin.UserId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.PasswordHash, legacy)));

        var response = await App.Browser().PostAsync("/Account/Login",
            ("Email", World.Admin.Email), ("Password", "admin123"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_new_caterer_waits_for_approval()
    {
        int roleId = await App.DbAsync(db => db.Roles.Where(r => r.Name == "Caterer").Select(r => r.RoleId).SingleAsync());
        var visitor = App.Browser();
        await visitor.GetAsync("/Account/Register");
        App.Clock.Offset = TimeSpan.FromSeconds(4);

        var response = await visitor.PostAsync("/Account/Register",
            ("FullName", "Fresh Kitchen"), ("Email", "fresh@test.local"), ("RoleId", roleId),
            ("Password", World.Password), ("ConfirmPassword", World.Password), ("Website", ""));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.False(await App.DbAsync(db => db.CatererProfiles
            .Where(c => c.BrandName == "Fresh Kitchen").Select(c => c.IsApproved).SingleAsync()));
    }

    [Fact]
    public async Task A_missing_caterer_profile_is_recreated_unapproved()
    {
        await App.DbAsync(async db =>
        {
            await db.MenuItems.Where(m => m.CatererProfileId == World.Pending.CatererProfileId).ExecuteDeleteAsync();
            return await db.CatererProfiles.Where(c => c.CatererProfileId == World.Pending.CatererProfileId).ExecuteDeleteAsync();
        });
        var pending = await App.SignInAsync("pending@test.local");

        await pending.GetAsync("/Profile/EditCaterer");

        Assert.False(await App.DbAsync(db => db.CatererProfiles
            .Where(c => c.UserId == World.Pending.UserId).Select(c => c.IsApproved).SingleAsync()));
    }

    [Fact]
    public async Task A_pending_caterers_package_cannot_be_viewed_or_ordered()
    {
        var customer = await App.SignInAsync(World.Customer.Email);

        var details = await customer.GetAsync($"/Menu/Details/{World.PendingMenu.MenuItemId}");
        var add = await customer.PostAsync("/Cart/Add",
            ("menuItemId", World.PendingMenu.MenuItemId), ("quantity", 10));
        await customer.CheckoutAsync();

        Assert.Equal(HttpStatusCode.NotFound, details.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(0, await App.DbAsync(db => db.Orders.CountAsync()));
    }

    [Fact]
    public async Task Only_an_admin_can_approve_a_caterer()
    {
        int id = World.Pending.CatererProfileId;
        var pending = await App.SignInAsync("pending@test.local");
        await pending.PostAsync("/Admin/SetCatererApproval", ("id", id), ("approved", true));
        Assert.False(await ApprovalAsync(id));

        var admin = await App.SignInAsync(World.Admin.Email);
        Assert.Contains("Pending Kitchen", await admin.GetStringAsync("/Admin/Caterers"));
        await admin.PostAsync("/Admin/SetCatererApproval", ("id", id), ("approved", true));

        Assert.True(await ApprovalAsync(id));
    }

    [Fact]
    public async Task A_deactivated_user_loses_access_at_once()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await App.DbAsync(db => db.Users
            .Where(u => u.UserId == World.Customer.UserId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false)));

        var response = await customer.GetAsync("/Cart");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task A_link_cannot_sign_someone_out()
    {
        var customer = await App.SignInAsync(World.Customer.Email);

        await customer.GetAsync("/Account/Logout");
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync("/Cart")).StatusCode);

        await customer.PostAsync("/Account/Logout");
        Assert.Equal(HttpStatusCode.Redirect, (await customer.GetAsync("/Cart")).StatusCode);
    }

    [Fact]
    public async Task Reviewers_full_names_are_not_published()
    {
        await App.DbAsync(async db =>
        {
            var item = new OrderItem
            {
                MenuItemId = World.Alpha.MenuItemId, MenuItemName = "Alpha Feast",
                Quantity = 10, UnitPrice = 100, Subtotal = 1000
            };
            var order = new Order
            {
                UserId = World.OtherCustomer.UserId, CatererProfileId = World.CatererA.CatererProfileId, TotalPrice = 1000,
                OrderStatus = OrderStatus.Completed, PaymentStatus = PaymentStatus.Paid, EventAt = DateTime.UtcNow, OrderItems = [item],
                Payment = new Payment { Amount = 1000, CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow, PaidAt = DateTime.UtcNow }
            };
            db.Orders.Add(order);
            db.Ratings.Add(new Rating
            {
                UserId = World.OtherCustomer.UserId, Order = order, OrderItem = item,
                MenuItemId = World.Alpha.MenuItemId, CatererProfileId = World.CatererA.CatererProfileId,
                MenuRating = 5, CatererRating = 5, Comment = "Lovely evening"
            });
            return await db.SaveChangesAsync();
        });
        var customer = await App.SignInAsync(World.Customer.Email);

        string page = await customer.GetStringAsync($"/Menu/Details/{World.Alpha.MenuItemId}");

        Assert.Contains("Lovely evening", page);
        Assert.DoesNotContain("Mert Kaya", page);
        Assert.Contains("Mert K.", page);
    }

    [Theory]
    [InlineData(new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C, 0x3E }, false)]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 }, true)]
    public async Task Only_real_images_can_be_uploaded(byte[] content, bool accepted)
    {
        var caterer = await App.SignInAsync("a@test.local");
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        var form = new MultipartFormDataContent
        {
            { new StringContent("Alpha Kitchen"), "FullName" },
            { new StringContent("Alpha Kitchen"), "BrandName" },
            { new StringContent(await caterer.TokenAsync()), "__RequestVerificationToken" },
            { file, "ProfileImageFile", "photo.png" }
        };

        await caterer.PostAsync("/Profile/EditCaterer", form);

        string uploads = Path.Combine(App.WebRoot, "uploads");
        int saved = Directory.Exists(uploads)
            ? Directory.GetFiles(uploads, "*", SearchOption.AllDirectories).Length
            : 0;
        Assert.Equal(accepted ? 1 : 0, saved);
    }

    private Task<bool> ApprovalAsync(int catererProfileId) => App.DbAsync(db => db.CatererProfiles
        .Where(c => c.CatererProfileId == catererProfileId)
        .Select(c => c.IsApproved)
        .SingleAsync());
}

public class TwoFactorTests : AppTest
{
    protected override bool TwoFactor => true;

    [Theory]
    [InlineData(1, true)]
    [InlineData(6, false)]
    public async Task A_code_expires_after_five_minutes(int minutes, bool accepted)
    {
        var customer = App.Browser();
        await customer.PostAsync("/Account/Login",
            ("Email", World.Customer.Email), ("Password", World.Password));
        string code = Regex.Match(Assert.Single(App.Email.Sent).Body, @"\d{6}").Value;
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync("/Account/VerifyTwoFactor")).StatusCode);

        App.Clock.Offset = TimeSpan.FromMinutes(minutes);
        var response = await customer.PostAsync("/Account/VerifyTwoFactor", ("Code", code));

        Assert.Equal(accepted ? HttpStatusCode.Redirect : HttpStatusCode.OK, response.StatusCode);
    }
}
