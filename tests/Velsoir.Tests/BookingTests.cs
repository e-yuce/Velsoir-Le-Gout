using System.Net;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;

namespace Velsoir.Tests;

public class BookingTests : AppTest
{
    private static readonly DateOnly Day = Browse.EventDay;

    [Fact]
    public async Task An_order_keeps_when_where_and_who_to_call()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);

        await customer.CheckoutAsync();

        var order = await App.DbAsync(db => db.Orders.Include(o => o.StatusChanges).SingleAsync());
        // 18:30 in Istanbul is 15:30 UTC all year.
        Assert.Equal(Day.ToDateTime(new TimeOnly(15, 30)), order.EventAt);
        Assert.Equal("Çankaya", order.EventDistrict);
        Assert.Equal("Test Street 1", order.EventAddress);
        Assert.Equal("Deniz Yilmaz", order.ContactName);
        Assert.Equal("0500 000 00 00", order.ContactPhone);
        Assert.Equal(OrderStatus.AwaitingCaterer, order.OrderStatus);
        Assert.Equal(
            [(null, OrderStatus.AwaitingPayment), (OrderStatus.AwaitingPayment, OrderStatus.AwaitingCaterer)],
            order.StatusChanges.OrderBy(c => c.OrderStatusChangeId).Select(c => (c.FromStatus, c.ToStatus)));
        Assert.All(order.StatusChanges, c => Assert.Equal(World.Customer.UserId, c.ChangedByUserId));
    }

    [Theory]
    [InlineData("Event.Date", "")]
    [InlineData("Event.Time", "")]
    [InlineData("Event.District", "")]
    [InlineData("Event.District", "Kadıköy")]
    [InlineData("Event.Address", "")]
    [InlineData("Event.ContactName", "")]
    [InlineData("Event.ContactPhone", "call me")]
    public async Task Checkout_needs_complete_event_details(string field, string value)
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);

        var response = await customer.CheckoutAsync(change: (field, value));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, await App.DbAsync(db => db.Orders.CountAsync()));
        Assert.Equal(1, await App.DbAsync(db => db.CartLines.CountAsync()));
    }

    [Fact]
    public async Task Turkish_checkout_explains_bad_contact_details_price_changes_and_unavailable_dates()
    {
        var customer = await App.SignInAsync(World.Customer.Email);
        customer.DefaultRequestHeaders.Remove("Cookie");
        await customer.AddAlphaAsync(World);
        await SetAsync(c => c.BlockedDates.Add(new CatererBlockedDate { Date = Day }));

        var phone = await customer.PlaceOrderAsync(change: ("Event.ContactPhone", "abc"));
        Assert.Contains("Geçerli bir telefon", WebUtility.HtmlDecode(await phone.Content.ReadAsStringAsync()));
        var price = await customer.PlaceOrderAsync(expectedTotal: 1m);
        var page = WebUtility.HtmlDecode(await price.Content.ReadAsStringAsync());
        Assert.Contains("Fiyat değişti", page);
        Assert.Contains("2.360,00 TL", page);
        var blocked = await customer.PlaceOrderAsync();
        Assert.Contains($"{Day:dd.MM.yyyy} tarihinde müsait değil", WebUtility.HtmlDecode(await blocked.Content.ReadAsStringAsync()));
        Assert.Equal(0, await App.DbAsync(db => db.Orders.CountAsync()));
    }

    [Fact]
    public async Task An_event_must_respect_the_lead_time()
    {
        await SetAsync(c => c.LeadTimeDays = 5);
        DateOnly today = Istanbul.Today(App.Clock);

        Assert.False(await BookAsync(World.Customer, today.AddDays(4)));
        Assert.True(await BookAsync(World.Customer, today.AddDays(5)));
    }

    [Fact]
    public async Task An_event_cannot_be_more_than_a_year_away()
    {
        Assert.False(await BookAsync(World.Customer, Istanbul.Today(App.Clock).AddDays(BookingRules.MaxDaysAhead + 1)));
    }

    [Fact]
    public async Task A_blocked_day_cannot_be_booked()
    {
        await SetAsync(c => c.BlockedDates.Add(new CatererBlockedDate { Date = Day }));

        Assert.False(await BookAsync(World.Customer, Day));
        Assert.True(await BookAsync(World.Customer, Day.AddDays(1)));
    }

    [Fact]
    public async Task A_caterer_is_booked_only_in_the_districts_they_serve()
    {
        await SetAsync(c => c.ServedDistricts = ["Mamak"]);

        Assert.False(await BookAsync(World.Customer, Day));
    }

    [Fact]
    public async Task A_full_day_takes_no_more_orders()
    {
        await SetAsync(c => c.MaxEventsPerDay = 1);

        Assert.True(await BookAsync(World.Customer, Day));
        Assert.False(await BookAsync(World.OtherCustomer, Day));
        Assert.True(await BookAsync(World.OtherCustomer, Day.AddDays(1)));
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Declined, true)]
    [InlineData(OrderStatus.Refunded, true)]
    [InlineData(OrderStatus.Confirmed, false)]
    [InlineData(OrderStatus.Disputed, false)]
    public async Task Only_an_order_that_will_not_happen_frees_its_slot(OrderStatus status, bool free)
    {
        await SetAsync(c => c.MaxEventsPerDay = 1);
        await BookAsync(World.Customer, Day);
        await App.DbAsync(db => db.Orders.ExecuteUpdateAsync(s => s.SetProperty(o => o.OrderStatus, status)));

        Assert.Equal(free, await BookAsync(World.OtherCustomer, Day));
    }

    // The day belongs to Istanbul, not to UTC: 01:00 there is still the day before in UTC.
    [Fact]
    public async Task A_day_starts_at_midnight_in_Istanbul()
    {
        await SetAsync(c => c.MaxEventsPerDay = 1);

        Assert.True(await BookAsync(World.Customer, Day, "01:00"));
        Assert.True(await BookAsync(World.OtherCustomer, Day.AddDays(-1), "23:00"));
        Assert.False(await BookAsync(World.OtherCustomer, Day, "23:00"));
    }

    [Fact]
    public async Task Two_customers_cannot_both_take_the_last_slot()
    {
        await SetAsync(c => c.MaxEventsPerDay = 1);
        var first = await App.SignInAsync(World.Customer.Email);
        var second = await App.SignInAsync(World.OtherCustomer.Email);

        for (int round = 0; round < 8; round++)
        {
            string day = Day.AddDays(round).ToString("yyyy-MM-dd");
            await first.PostAsync("/Cart/Clear");
            await second.PostAsync("/Cart/Clear");
            await first.AddAlphaAsync(World);
            await second.AddAlphaAsync(World);

            await Task.WhenAll(
                first.CheckoutAsync(change: ("Event.Date", day)),
                second.CheckoutAsync(change: ("Event.Date", day)));

            Assert.Equal(round + 1, await App.DbAsync(db => db.Orders.CountAsync()));
        }
    }

    [Fact]
    public async Task One_full_caterer_stops_the_whole_cart()
    {
        await SetAsync(c => c.MaxEventsPerDay = 1);
        await BookAsync(World.OtherCustomer, Day);
        var customer = await App.SignInAsync(World.Customer.Email);
        await customer.AddAlphaAsync(World);
        await customer.AddBetaAsync(World);

        string page = await (await customer.CheckoutAsync()).Content.ReadAsStringAsync();

        Assert.Contains("Alpha Kitchen is fully booked", page);
        Assert.Equal(1, await App.DbAsync(db => db.Orders.CountAsync()));
        Assert.Equal(2, await App.DbAsync(db => db.CartLines.CountAsync()));
    }

    [Fact]
    public async Task A_caterer_sets_their_own_booking_rules()
    {
        var caterer = await App.SignInAsync(World.CatererA.User.Email);

        await caterer.PostAsync("/Availability/Save",
            ("MaxEventsPerDay", 3), ("LeadTimeDays", 7), ("ServedDistricts", "Mamak"), ("ServedDistricts", "Çankaya"));
        await caterer.PostAsync("/Availability/Block", ("date", Day.ToString("yyyy-MM-dd")));

        var saved = await App.DbAsync(db => db.CatererProfiles.Include(c => c.BlockedDates)
            .SingleAsync(c => c.CatererProfileId == World.CatererA.CatererProfileId));
        Assert.Equal((3, 7), (saved.MaxEventsPerDay, saved.LeadTimeDays));
        Assert.Equal(["Çankaya", "Mamak"], saved.ServedDistricts.Order(StringComparer.Ordinal).Reverse());
        Assert.Equal(Day, Assert.Single(saved.BlockedDates).Date);

        await caterer.PostAsync("/Availability/Unblock", ("date", Day.ToString("yyyy-MM-dd")));
        Assert.Equal(0, await App.DbAsync(db => db.CatererBlockedDates.CountAsync()));
    }

    [Theory]
    [InlineData(0, 3, "Mamak")]
    [InlineData(2, -1, "Mamak")]
    [InlineData(2, 3, "Kadıköy")]
    [InlineData(2, 3, "")]
    public async Task Impossible_booking_rules_are_refused(int perDay, int leadTime, string district)
    {
        var caterer = await App.SignInAsync(World.CatererA.User.Email);

        await caterer.PostAsync("/Availability/Save",
            ("MaxEventsPerDay", perDay), ("LeadTimeDays", leadTime), ("ServedDistricts", district));

        var saved = await App.DbAsync(db => db.CatererProfiles
            .SingleAsync(c => c.CatererProfileId == World.CatererA.CatererProfileId));
        Assert.Equal(World.CatererA.MaxEventsPerDay, saved.MaxEventsPerDay);
        Assert.Equal(World.CatererA.LeadTimeDays, saved.LeadTimeDays);
        Assert.Empty(saved.ServedDistricts);
    }

    private Task<int> SetAsync(Action<CatererProfile> change) => App.DbAsync(async db =>
    {
        change(await db.CatererProfiles.Include(c => c.BlockedDates)
            .SingleAsync(c => c.CatererProfileId == World.CatererA.CatererProfileId));
        return await db.SaveChangesAsync();
    });

    /// <summary>Tries to book caterer A and says whether an order was made.</summary>
    private async Task<bool> BookAsync(User who, DateOnly day, string time = "18:30")
    {
        int before = await App.DbAsync(db => db.Orders.CountAsync());
        var customer = await App.SignInAsync(who.Email);
        await customer.PostAsync("/Cart/Clear");
        await customer.AddAlphaAsync(World);
        await customer.CheckoutAsync(null, ("Event.Date", day.ToString("yyyy-MM-dd")), ("Event.Time", time));
        return await App.DbAsync(db => db.Orders.CountAsync()) > before;
    }
}
