using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Project.Models;
using Project.Services;

namespace Velsoir.Tests;

public class RefundTests : AppTest
{
    private const string CatererEmail = "a@test.local";

    [Fact]
    public async Task Part_of_the_price_can_be_given_back()
    {
        int id = await DisputedOrderAsync();
        var admin = await App.SignInAsync(World.Admin.Email);

        await SettleAsync(admin, id, "360.50");

        var order = await FindAsync(id);
        Assert.Equal((OrderStatus.Completed, PaymentStatus.PartlyRefunded), (order.OrderStatus, order.PaymentStatus));
        Assert.Equal(360.50m, order.Refund!.Amount);
        Assert.NotNull(order.Refund.CompletedAt);

        // 2360 - 360.50 is left, and 10% of that is commission.
        foreach (string page in new[]
        {
            await admin.GetStringAsync("/Admin"),
            await (await App.SignInAsync(CatererEmail)).GetStringAsync("/Caterer/Dashboard")
        })
        {
            Assert.Contains("1,999.50 TL", page);
            Assert.Contains("199.95 TL", page);
        }

        var customer = await App.SignInAsync(World.Customer.Email);
        Assert.Contains("360.50 TL given back", await customer.GetStringAsync("/Orders/MyOrders"));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("2360")]
    [InlineData("2360.01")]
    [InlineData("10.005")]
    [InlineData("a lot")]
    public async Task An_impossible_refund_changes_nothing(string amount)
    {
        int id = await DisputedOrderAsync();

        await SettleAsync(await App.SignInAsync(World.Admin.Email), id, amount);

        var order = await FindAsync(id);
        Assert.Equal((OrderStatus.Disputed, PaymentStatus.Paid), (order.OrderStatus, order.PaymentStatus));
        Assert.Null(order.Refund);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    public async Task A_problem_can_be_settled_without_a_refund(string amount)
    {
        int id = await DisputedOrderAsync();

        await SettleAsync(await App.SignInAsync(World.Admin.Email), id, amount);

        var order = await FindAsync(id);
        Assert.Equal((OrderStatus.Completed, PaymentStatus.Paid), (order.OrderStatus, order.PaymentStatus));
        Assert.Null(order.Refund);
    }

    [Fact]
    public async Task Only_settling_a_problem_can_give_back_a_part()
    {
        int id = await OrderAsync();
        var customer = await App.SignInAsync(World.Customer.Email);

        await customer.PostAsync("/OrderSteps/Move", ("orderId", id), ("to", OrderStatus.Cancelled), ("partialRefund", "1"));

        Assert.Equal(2360m, (await FindAsync(id)).Refund!.Amount);
    }

    [Fact]
    public async Task One_payment_for_two_caterers_is_refunded_per_order()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.AddBetaAsync(World);
        await customer.CheckoutAsync();
        Assert.Equal(4360m, await App.DbAsync(db => db.Payments.Select(p => p.Amount).SingleAsync()));
        int id = await App.DbAsync(db => db.Orders
            .Where(o => o.CatererProfileId == World.CatererA.CatererProfileId).Select(o => o.OrderId).SingleAsync());

        await (await App.SignInAsync(CatererEmail)).PostAsync("/OrderSteps/Move",
            ("orderId", id), ("to", OrderStatus.Declined), ("reason", "Too busy"));

        var orders = await App.DbAsync(db => db.Orders.OrderBy(o => o.TotalPrice).ToListAsync());
        Assert.Equal([PaymentStatus.Paid, PaymentStatus.Refunded], orders.Select(o => o.PaymentStatus));
        Assert.Equal(2360m, await App.DbAsync(db => db.Refunds.Select(r => r.Amount).SingleAsync()));
    }

    [Fact]
    public async Task A_refund_without_an_answer_is_asked_for_again()
    {
        int id = await OrderAsync();
        App.Notices.IsCut = true;
        App.Clock.Offset = TimeSpan.Zero;
        await (await App.SignInAsync(CatererEmail)).PostAsync("/OrderSteps/Move",
            ("orderId", id), ("to", OrderStatus.Declined), ("reason", "Too busy"));

        // Called off, but the money is not back yet, and the page must not claim it is.
        var order = await FindAsync(id);
        Assert.Equal((OrderStatus.Declined, PaymentStatus.Paid), (order.OrderStatus, order.PaymentStatus));
        Assert.Contains("on its way back",
            await (await App.SignInAsync(World.Customer.Email)).GetStringAsync("/Orders/MyOrders"));

        // Long enough for the payment company to give up on its own.
        await Task.Delay(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);
        App.Notices.IsCut = false;
        App.Clock.Offset = TimeSpan.FromMinutes(6);
        using (var scope = App.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<PaymentService>().RepeatRefundsAsync();
        }

        Assert.Equal(PaymentStatus.Refunded, (await FindAsync(id)).PaymentStatus);
        Assert.Equal(1, await App.DbAsync(db => db.PaymentNotices.CountAsync(n => n.Type == Notice.RefundSucceeded)));
    }

    [Fact]
    public async Task The_database_refuses_a_second_refund_for_an_order()
    {
        int id = await OrderAsync();
        await (await App.SignInAsync(World.Customer.Email)).PostAsync("/OrderSteps/Move",
            ("orderId", id), ("to", OrderStatus.Cancelled));

        await Assert.ThrowsAsync<SqlException>(() => App.DbAsync(db => db.Database.ExecuteSqlAsync(
            $"INSERT Refunds (OrderId, Amount, RequestedAt) VALUES ({id}, 1, GETUTCDATE())")));
    }

    private async Task<int> OrderAsync()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.CheckoutAsync();
        return await App.DbAsync(db => db.Orders.Select(o => o.OrderId).SingleAsync());
    }

    private async Task<int> DisputedOrderAsync()
    {
        int id = await OrderAsync();
        await App.DbAsync(db => db.Orders.ExecuteUpdateAsync(s => s.SetProperty(o => o.OrderStatus, OrderStatus.Disputed)));
        return id;
    }

    private static Task<HttpResponseMessage> SettleAsync(HttpClient admin, int id, string amount) =>
        admin.PostAsync("/OrderSteps/Move",
            ("orderId", id), ("to", OrderStatus.Completed), ("reason", "Cold food"), ("partialRefund", amount));

    private Task<Order> FindAsync(int id) => App.DbAsync(db => db.Orders.Include(o => o.Refund).SingleAsync(o => o.OrderId == id));
}
