using System.Net;
using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Velsoir.Tests;

public class OrderStepTests : AppTest
{
    private const string CatererEmail = "a@test.local";

    [Fact]
    public async Task An_order_goes_from_request_to_review()
    {
        int id = await OrderAsync();
        var caterer = await App.SignInAsync(CatererEmail);
        await MoveAsync(caterer, id, OrderStatus.Confirmed);
        await MoveAsync(caterer, id, OrderStatus.Preparing);

        App.Clock.Offset = TimeSpan.FromDays(31);
        caterer = await App.SignInAsync(CatererEmail);
        await MoveAsync(caterer, id, OrderStatus.Delivered);
        var customer = await App.SignInAsync(World.Customer.Email);
        Assert.Equal(0, await ReviewAsync(customer));
        await MoveAsync(customer, id, OrderStatus.Completed);

        Assert.Equal(1, await ReviewAsync(customer));
        var history = await App.DbAsync(db => db.OrderStatusChanges.OrderBy(c => c.OrderStatusChangeId).ToListAsync());
        Assert.Equal(
            [
                (OrderStatus.AwaitingPayment, World.Customer.UserId),
                (OrderStatus.AwaitingCaterer, World.Customer.UserId),
                (OrderStatus.Confirmed, World.CatererA.UserId),
                (OrderStatus.Preparing, World.CatererA.UserId),
                (OrderStatus.Delivered, World.CatererA.UserId),
                (OrderStatus.Completed, World.Customer.UserId)
            ],
            history.Select(c => (c.ToStatus, c.ChangedByUserId)));
        Assert.Equal(history.SkipLast(1).Select(c => (OrderStatus?)c.ToStatus), history.Skip(1).Select(c => c.FromStatus));
    }

    [Theory]
    [InlineData("caterer", OrderStatus.AwaitingCaterer, OrderStatus.Declined)]
    [InlineData("customer", OrderStatus.AwaitingCaterer, OrderStatus.Cancelled)]
    [InlineData("customer", OrderStatus.Confirmed, OrderStatus.Cancelled)]
    [InlineData("admin", OrderStatus.Disputed, OrderStatus.Refunded)]
    public async Task Calling_an_order_off_gives_the_money_back(string who, OrderStatus from, OrderStatus to)
    {
        int id = await OrderAsync(from);

        await MoveAsync(await SignInAsync(who), id, to, "Kitchen closed");

        var order = await FindAsync(id);
        Assert.Equal((to, PaymentStatus.Refunded), (order.OrderStatus, order.PaymentStatus));
        Assert.Equal("Kitchen closed", order.StatusChanges.MaxBy(c => c.OrderStatusChangeId)!.Reason);
    }

    [Theory]
    [InlineData("customer", OrderStatus.AwaitingCaterer, OrderStatus.Confirmed)]
    [InlineData("customer", OrderStatus.AwaitingCaterer, OrderStatus.Completed)]
    [InlineData("customer", OrderStatus.Preparing, OrderStatus.Cancelled)]
    [InlineData("customer", OrderStatus.Disputed, OrderStatus.Refunded)]
    [InlineData("caterer", OrderStatus.AwaitingCaterer, OrderStatus.Delivered)]
    [InlineData("caterer", OrderStatus.Confirmed, OrderStatus.Declined)]
    [InlineData("caterer", OrderStatus.Delivered, OrderStatus.Completed)]
    [InlineData("caterer", OrderStatus.Cancelled, OrderStatus.Confirmed)]
    [InlineData("other caterer", OrderStatus.AwaitingCaterer, OrderStatus.Confirmed)]
    [InlineData("other customer", OrderStatus.AwaitingCaterer, OrderStatus.Cancelled)]
    [InlineData("admin", OrderStatus.AwaitingCaterer, OrderStatus.Confirmed)]
    public async Task Nobody_can_take_a_step_that_is_not_theirs(string who, OrderStatus from, OrderStatus to)
    {
        int id = await OrderAsync(from);

        await MoveAsync(await SignInAsync(who), id, to, "Please");

        var order = await FindAsync(id);
        Assert.Equal((from, PaymentStatus.Paid), (order.OrderStatus, order.PaymentStatus));
        Assert.Equal(2, order.StatusChanges.Count);
    }

    [Theory]
    [InlineData("caterer", OrderStatus.AwaitingCaterer, OrderStatus.Declined)]
    [InlineData("customer", OrderStatus.Delivered, OrderStatus.Disputed)]
    public async Task Bad_news_needs_a_reason(string who, OrderStatus from, OrderStatus to)
    {
        int id = await OrderAsync(from);
        var client = await SignInAsync(who);

        await MoveAsync(client, id, to, " ");
        Assert.Equal(from, (await FindAsync(id)).OrderStatus);

        await MoveAsync(client, id, to, "The food was cold");
        Assert.Equal(to, (await FindAsync(id)).OrderStatus);
    }

    [Fact]
    public async Task An_order_cannot_be_delivered_before_the_event()
    {
        int id = await OrderAsync(OrderStatus.Preparing);

        await MoveAsync(await App.SignInAsync(CatererEmail), id, OrderStatus.Delivered);

        Assert.Equal(OrderStatus.Preparing, (await FindAsync(id)).OrderStatus);
    }

    [Fact]
    public async Task Accepting_and_cancelling_at_once_leaves_one_clear_history()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        var caterer = await App.SignInAsync(CatererEmail);

        for (int round = 0; round < 6; round++)
        {
            int id = await OrderAsync(day: round);

            await Task.WhenAll(
                MoveAsync(caterer, id, OrderStatus.Declined, "Too busy"),
                MoveAsync(customer, id, OrderStatus.Cancelled));

            var order = await FindAsync(id);
            Assert.Equal(3, order.StatusChanges.Count);
            Assert.Equal(order.OrderStatus, order.StatusChanges.MaxBy(c => c.OrderStatusChangeId)!.ToStatus);
        }
    }

    [Fact]
    public async Task The_other_side_hears_about_every_step()
    {
        int id = await OrderAsync();
        App.Email.Sent.Clear();

        await MoveAsync(await App.SignInAsync(CatererEmail), id, OrderStatus.Confirmed);
        Assert.Equal(World.Customer.Email, Assert.Single(App.Email.Sent).To);

        await MoveAsync(await App.SignInAsync(World.Customer.Email), id, OrderStatus.Cancelled);
        Assert.Equal(CatererEmail, App.Email.Sent[^1].To);
        Assert.Equal(1, await App.DbAsync(db => db.CatererNotifications.CountAsync(n => n.NotificationType == "OrderCancelled")));
    }

    [Fact]
    public async Task Called_off_orders_do_not_count_as_revenue()
    {
        int id = await OrderAsync();
        var caterer = await App.SignInAsync(CatererEmail);
        Assert.Contains("<dd>2,360.00 TL</dd>", await caterer.GetStringAsync("/Caterer/Dashboard"));

        await MoveAsync(caterer, id, OrderStatus.Declined, "Too busy");

        var dashboard = await caterer.GetStringAsync("/Caterer/Dashboard");
        Assert.DoesNotContain("2,360.00 TL", dashboard);
        Assert.Contains("<dd>0.00 TL</dd>", dashboard);
    }

    [Fact]
    public async Task Each_side_sees_only_its_own_buttons()
    {
        int id = await OrderAsync();

        string caterer = await (await App.SignInAsync(CatererEmail)).GetStringAsync("/CatererOrders");
        string customer = await (await App.SignInAsync(World.Customer.Email)).GetStringAsync("/Orders/MyOrders");

        Assert.Contains("value=\"Confirmed\"", caterer);
        Assert.Contains("value=\"Declined\"", caterer);
        Assert.DoesNotContain("name=\"to\" value=\"Cancelled\"", caterer);
        Assert.Contains("name=\"to\" value=\"Cancelled\"", customer);
        Assert.DoesNotContain("name=\"to\" value=\"Confirmed\"", customer);
    }

    [Fact]
    public async Task An_admin_sees_and_settles_reported_problems()
    {
        int id = await OrderAsync(OrderStatus.Disputed);
        var admin = await App.SignInAsync(World.Admin.Email);

        Assert.Contains($"Order #{id}", await admin.GetStringAsync("/Admin/Orders"));
        await MoveAsync(admin, id, OrderStatus.Completed, "Settled by phone");

        Assert.Equal(OrderStatus.Completed, (await FindAsync(id)).OrderStatus);
        var customer = await App.SignInAsync(World.Customer.Email);
        Assert.NotEqual(HttpStatusCode.OK, (await customer.GetAsync("/Admin/Orders")).StatusCode);
    }

    private Task<HttpClient> SignInAsync(string who) => App.SignInAsync(who switch
    {
        "customer" => World.Customer.Email,
        "other customer" => World.OtherCustomer.Email,
        "caterer" => CatererEmail,
        "other caterer" => "b@test.local",
        _ => World.Admin.Email
    });

    private async Task<int> OrderAsync(OrderStatus status = OrderStatus.AwaitingCaterer, int day = 0)
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.CheckoutAsync(change: ("Event.Date", Browse.EventDay.AddDays(day).ToString("yyyy-MM-dd")));
        int id = await App.DbAsync(db => db.Orders.MaxAsync(o => o.OrderId));
        await App.DbAsync(db => db.Orders.Where(o => o.OrderId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.OrderStatus, status)));
        return id;
    }

    private static Task<HttpResponseMessage> MoveAsync(HttpClient client, int orderId, OrderStatus to, string reason = "") =>
        client.PostAsync("/OrderSteps/Move", ("orderId", orderId), ("to", to), ("reason", reason));

    private Task<Order> FindAsync(int id) => App.DbAsync(db => db.Orders
        .Include(o => o.StatusChanges).SingleAsync(o => o.OrderId == id));

    private async Task<int> ReviewAsync(HttpClient customer)
    {
        int itemId = await App.DbAsync(db => db.OrderItems.Select(i => i.OrderItemId).SingleAsync());
        await customer.PostAsync("/Ratings/Create",
            ("OrderItemId", itemId), ("MenuRating", 5), ("CatererRating", 4), ("Comment", "Lovely"));
        return await App.DbAsync(db => db.Ratings.CountAsync());
    }
}
