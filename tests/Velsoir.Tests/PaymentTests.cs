using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Project.Models;
using Project.Services;

namespace Velsoir.Tests;

public class PaymentTests : AppTest
{
    private const decimal AlphaTotal = 2360m;
    private const string CatererEmail = "a@test.local";

    private HttpClient _customer = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _customer = await App.SignInAsync(World.Customer.Email);
    }

    [Fact]
    public async Task Nobody_hears_about_an_order_before_it_is_paid()
    {
        int paymentId = await PlaceAsync();
        int orderId = await App.DbAsync(db => db.Orders.Select(o => o.OrderId).SingleAsync());
        var caterer = await App.SignInAsync(CatererEmail);

        // Coming back from the payment page is not proof of a payment.
        Assert.Contains("Waiting for your payment", await _customer.GetStringAsync($"/Payment/Result/{paymentId}"));

        Assert.Equal((OrderStatus.AwaitingPayment, PaymentStatus.Unpaid), await StateAsync());
        Assert.DoesNotContain($"Order #{orderId}", await caterer.GetStringAsync("/CatererOrders"));
        Assert.Equal(HttpStatusCode.NotFound, (await caterer.GetAsync($"/Documents/Receipt?orderId={orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await caterer.GetAsync($"/Documents/Agreement?orderId={orderId}")).StatusCode);
        Assert.Empty(App.Email.Sent);
        Assert.Equal(0, await App.DbAsync(db => db.CatererNotifications.CountAsync()));
    }

    [Theory]
    [InlineData(DemoPayChoice.Pay, 1)]
    [InlineData(DemoPayChoice.PayWithDoubleNotice, 2)]
    public async Task A_payment_counts_once_however_often_it_is_reported(DemoPayChoice choice, int notices)
    {
        int paymentId = await PlaceAsync();

        await _customer.PayAsync(paymentId, choice);

        Assert.Equal(notices, App.Notices.Sent.Count);
        await AssertPaidOnceAsync();
    }

    [Fact]
    public async Task The_same_notice_many_times_at_once_counts_once()
    {
        int paymentId = await PlaceAsync();
        string body = Body(paymentId);

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SendAsync("msg_same", body)));

        Assert.All(answers, a => Assert.Equal(HttpStatusCode.NoContent, a));
        await AssertPaidOnceAsync();
    }

    [Fact]
    public async Task A_second_notice_with_another_id_changes_nothing()
    {
        int paymentId = await PlaceAsync();

        await SendAsync("msg_one", Body(paymentId));
        await SendAsync("msg_two", Body(paymentId));

        Assert.Equal((OrderStatus.AwaitingCaterer, PaymentStatus.Paid), await StateAsync());
        Assert.Equal(1, App.Email.CountFor(CatererEmail));
        Assert.Equal(0, await App.DbAsync(db => db.Refunds.CountAsync()));
    }

    [Fact]
    public async Task A_forged_notice_is_refused()
    {
        int paymentId = await PlaceAsync();
        string body = Body(paymentId);

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync("msg_1", body, secret: NoticeSignature.NewSecret()));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync("msg_1", body, sentBody: body + " "));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync("msg_1", body, age: TimeSpan.FromMinutes(6)));
        var unsigned = await App.Browser().PostAsync("/PaymentNotices", new StringContent(body));
        Assert.Equal(HttpStatusCode.Unauthorized, unsigned.StatusCode);

        Assert.Equal((OrderStatus.AwaitingPayment, PaymentStatus.Unpaid), await StateAsync());
    }

    [Fact]
    public async Task A_copied_notice_cannot_be_used_again_later()
    {
        int paymentId = await PlaceAsync();
        await _customer.PayAsync(paymentId);
        var (id, timestamp, signature, body) = App.Notices.Sent.Single();

        Assert.Equal(HttpStatusCode.NoContent, await SendRawAsync(id, timestamp, signature, body));
        await AssertPaidOnceAsync();

        App.Clock.Offset = TimeSpan.FromMinutes(6);
        Assert.Equal(HttpStatusCode.Unauthorized, await SendRawAsync(id, timestamp, signature, body));
    }

    [Theory]
    [InlineData("amount")]
    [InlineData("currency")]
    [InlineData("payment")]
    [InlineData("type")]
    [InlineData("json")]
    public async Task A_signed_notice_that_does_not_match_changes_nothing(string wrong)
    {
        int paymentId = await PlaceAsync();
        string body = wrong switch
        {
            "amount" => Body(paymentId, amount: 1),
            "currency" => Body(paymentId, currency: "USD"),
            "payment" => Body(paymentId + 1),
            "type" => Body(paymentId, type: "payment.imagined"),
            _ => "not json"
        };

        Assert.Equal(HttpStatusCode.BadRequest, await SendAsync("msg_1", body));

        Assert.Equal((OrderStatus.AwaitingPayment, PaymentStatus.Unpaid), await StateAsync());
        Assert.Equal(0, await App.DbAsync(db => db.PaymentNotices.CountAsync()));
    }

    [Fact]
    public async Task A_failed_payment_can_be_tried_again()
    {
        int paymentId = await PlaceAsync();

        var back = await _customer.PayAsync(paymentId, DemoPayChoice.Decline);

        Assert.Equal($"/Payment/Result/{paymentId}", back.Headers.Location!.OriginalString);
        Assert.Contains("Payment failed", await _customer.GetStringAsync($"/Payment/Result/{paymentId}"));
        Assert.Equal((OrderStatus.AwaitingPayment, PaymentStatus.Unpaid), await StateAsync());

        await _customer.PayAsync(paymentId);
        await AssertPaidOnceAsync();
    }

    [Fact]
    public async Task An_old_failure_is_not_shown_after_paying_again()
    {
        int paymentId = await PlaceAsync();
        await _customer.PayAsync(paymentId, DemoPayChoice.Decline);
        App.Notices.IsCut = true;

        await _customer.PayAsync(paymentId);

        string page = await _customer.GetStringAsync($"/Payment/Result/{paymentId}");
        Assert.DoesNotContain("Payment failed", page);
        Assert.Contains("Waiting for your payment", page);

        App.Notices.IsCut = false;
        await WaitForPaidAsync();
    }

    [Fact]
    public async Task A_late_notice_still_arrives()
    {
        int paymentId = await PlaceAsync();

        await _customer.PayAsync(paymentId, DemoPayChoice.PayWithLateNotice);

        Assert.Equal((OrderStatus.AwaitingPayment, PaymentStatus.Unpaid), await StateAsync());
        await WaitForPaidAsync();
    }

    [Fact]
    public async Task A_notice_that_could_not_be_delivered_is_sent_again()
    {
        int paymentId = await PlaceAsync();
        App.Notices.IsCut = true;
        await _customer.PayAsync(paymentId);
        Assert.Equal((OrderStatus.AwaitingPayment, PaymentStatus.Unpaid), await StateAsync());

        App.Notices.IsCut = false;

        await WaitForPaidAsync();
        lock (App.Notices.Sent)
        {
            Assert.Single(App.Notices.Sent.Select(n => n.Id).Distinct());
        }
    }

    [Fact]
    public async Task An_order_that_is_not_paid_in_time_gives_the_day_back()
    {
        await App.DbAsync(db => db.CatererProfiles.ExecuteUpdateAsync(s => s.SetProperty(c => c.MaxEventsPerDay, 1)));
        int paymentId = await PlaceAsync();
        var other = await App.SignInAsync(World.OtherCustomer.Email);
        await other.AddAlphaAsync(World);

        await CancelUnpaidAsync();
        await other.PlaceOrderAsync();
        Assert.Equal(1, await App.DbAsync(db => db.Orders.CountAsync()));

        App.Clock.Offset = PaymentService.TimeToPay + TimeSpan.FromMinutes(3);
        await CancelUnpaidAsync();
        await other.PlaceOrderAsync();
        Assert.Equal(2, await App.DbAsync(db => db.Orders.CountAsync()));

        var last = await App.DbAsync(db => db.OrderStatusChanges
            .Where(c => c.Order.PaymentId == paymentId).OrderBy(c => c.OrderStatusChangeId).LastAsync());
        Assert.Equal((OrderStatus.Cancelled, null, "Not paid in time"), (last.ToStatus, last.ChangedByUserId, last.Reason));
        Assert.Contains("Time is up", await _customer.GetStringAsync($"/Payment/Result/{paymentId}"));
        Assert.Contains("by the system", await _customer.GetStringAsync("/Orders/MyOrders"));
    }

    [Fact]
    public async Task The_payment_page_closes_when_the_time_is_over()
    {
        int paymentId = await PlaceAsync();
        string page = (await _customer.GetAsync($"/Payment/Pay/{paymentId}")).Headers.Location!.OriginalString;

        App.Clock.Offset = PaymentService.TimeToPay;
        await _customer.PostAsync(page, ("choice", DemoPayChoice.Pay));

        Assert.Empty(App.Notices.Sent);
        Assert.Equal($"/Payment/Result/{paymentId}",
            (await _customer.GetAsync($"/Payment/Pay/{paymentId}")).Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Money_that_comes_after_the_order_was_cancelled_goes_back()
    {
        int paymentId = await PlaceAsync();
        App.Clock.Offset = PaymentService.TimeToPay + TimeSpan.FromMinutes(3);
        await CancelUnpaidAsync();

        Assert.Equal(HttpStatusCode.NoContent, await SendAsync("msg_late", Body(paymentId)));

        Assert.Equal((OrderStatus.Cancelled, PaymentStatus.Refunded), await StateAsync());
        var refund = await App.DbAsync(db => db.Refunds.SingleAsync());
        Assert.Equal(AlphaTotal, refund.Amount);
        Assert.NotNull(refund.CompletedAt);
        Assert.Equal(0, App.Email.CountFor(CatererEmail));
        Assert.Contains("Paid too late", await _customer.GetStringAsync($"/Payment/Result/{paymentId}"));
    }

    [Fact]
    public async Task A_payment_and_the_time_limit_at_once_never_keep_money_for_a_cancelled_order()
    {
        for (int round = 0; round < 6; round++)
        {
            App.Clock.Offset = TimeSpan.Zero;
            int paymentId = await PlaceAsync(round);
            App.Clock.Offset = PaymentService.TimeToPay + TimeSpan.FromMinutes(3);

            await Task.WhenAll(CancelUnpaidAsync(), SendAsync($"msg_{round}", Body(paymentId)));

            var order = await App.DbAsync(db => db.Orders.SingleAsync(o => o.PaymentId == paymentId));
            Assert.Contains((order.OrderStatus, order.PaymentStatus), new[]
            {
                (OrderStatus.AwaitingCaterer, PaymentStatus.Paid),
                (OrderStatus.Cancelled, PaymentStatus.Refunded)
            });
        }
    }

    [Fact]
    public async Task Another_customer_cannot_open_the_payment()
    {
        int paymentId = await PlaceAsync();
        var stranger = await App.SignInAsync(World.OtherCustomer.Email);

        foreach (string page in new[] { "Pay", "Result", "State" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/Payment/{page}/{paymentId}")).StatusCode);
        }
    }

    [Fact]
    public async Task The_payment_page_asks_for_no_card_data()
    {
        int paymentId = await PlaceAsync();
        string page = await _customer.GetStringAsync(
            (await _customer.GetAsync($"/Payment/Pay/{paymentId}")).Headers.Location!.OriginalString);

        Assert.Contains("2,360.00 TL", page);
        Assert.All(
            System.Text.RegularExpressions.Regex.Matches(page, "<input[^>]*>"),
            input => Assert.Contains("type=\"hidden\"", input.Value));
    }

    private async Task<int> PlaceAsync(int day = 0)
    {
        await _customer.AddAlphaAsync(World);
        await _customer.PlaceOrderAsync(change: ("Event.Date", Browse.EventDay.AddDays(day).ToString("yyyy-MM-dd")));
        return await App.DbAsync(db => db.Payments.MaxAsync(p => p.PaymentId));
    }

    private async Task CancelUnpaidAsync()
    {
        using var scope = App.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<PaymentService>().CancelUnpaidAsync();
    }

    private Task<(OrderStatus, PaymentStatus)> StateAsync() => App.DbAsync(async db =>
    {
        var order = await db.Orders.SingleAsync();
        return (order.OrderStatus, order.PaymentStatus);
    });

    private async Task WaitForPaidAsync()
    {
        for (int i = 0; i < 100 && (await StateAsync()).Item2 != PaymentStatus.Paid; i++)
        {
            await Task.Delay(50);
        }

        Assert.Equal((OrderStatus.AwaitingCaterer, PaymentStatus.Paid), await StateAsync());
    }

    private async Task AssertPaidOnceAsync()
    {
        Assert.Equal((OrderStatus.AwaitingCaterer, PaymentStatus.Paid), await StateAsync());
        Assert.Equal(1, App.Email.CountFor(CatererEmail));
        Assert.Equal(1, App.Email.CountFor(World.Customer.Email));
        Assert.Equal(1, await App.DbAsync(db => db.CatererNotifications.CountAsync()));
        Assert.Equal(1, await App.DbAsync(db => db.PaymentNotices.CountAsync(n => n.Type == Notice.PaymentSucceeded)));
        Assert.Equal(2, await App.DbAsync(db => db.OrderStatusChanges.CountAsync()));
        Assert.Equal(0, await App.DbAsync(db => db.Refunds.CountAsync()));
    }

    private static string Body(
        int paymentId, string type = Notice.PaymentSucceeded, decimal amount = AlphaTotal, string currency = "TRY") =>
        JsonSerializer.Serialize(
            new Notice(type, DateTimeOffset.UnixEpoch, new NoticeData(paymentId, amount, currency)), JsonSerializerOptions.Web);

    /// <summary>Signs like the payment company does, unless told to do it wrong.</summary>
    private Task<HttpStatusCode> SendAsync(
        string id, string body, string? secret = null, string? sentBody = null, TimeSpan age = default)
    {
        secret ??= App.Services.GetRequiredService<DemoPay>().Secret;
        long timestamp = (App.Clock.GetUtcNow() - age).ToUnixTimeSeconds();
        string signature = NoticeSignature.Sign(secret, id, timestamp, Encoding.UTF8.GetBytes(body));

        return SendRawAsync(id, timestamp.ToString(CultureInfo.InvariantCulture), signature, Encoding.UTF8.GetBytes(sentBody ?? body));
    }

    private async Task<HttpStatusCode> SendRawAsync(string id, string timestamp, string signature, byte[] body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/PaymentNotices") { Content = new ByteArrayContent(body) };
        request.Headers.Add(NoticeSignature.IdHeader, id);
        request.Headers.Add(NoticeSignature.TimestampHeader, timestamp);
        request.Headers.Add(NoticeSignature.SignatureHeader, signature);
        return (await App.Browser().SendAsync(request)).StatusCode;
    }
}
