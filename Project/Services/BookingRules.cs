using Project.Models;

namespace Project.Services
{
    public sealed record BookingProblem(string Turkish, string English);

    /// <summary>The one place that decides whether a caterer can take an event.</summary>
    public static class BookingRules
    {
        public const int MaxDaysAhead = 365;
        public const int MaxLeadTimeDays = 90;
        public const int MaxEventsPerDay = 50;

        /// <summary>Orders in these states no longer take up the caterer's day.</summary>
        public static readonly OrderStatus[] FreesTheDay =
            [OrderStatus.Declined, OrderStatus.Cancelled, OrderStatus.Refunded];

        /// <summary>Why the caterer cannot take the event, or null when they can.</summary>
        public static BookingProblem? Check(
            CatererProfile caterer, DateOnly date, TimeOnly time, string district, bool isBlocked, int eventsThatDay, TimeProvider clock)
        {
            DateOnly today = Istanbul.Today(clock);
            DateOnly earliest = today.AddDays(caterer.LeadTimeDays);

            if (date < earliest || Istanbul.ToUtc(date, time) <= clock.GetUtcNow().UtcDateTime)
            {
                return caterer.LeadTimeDays == 0
                    ? new("Gelecekte bir tarih ve saat seçin.", "Choose a date and time in the future.")
                    : new($"{caterer.BrandName} için en az {caterer.LeadTimeDays} gün önce sipariş verin. En erken tarih: {earliest:dd.MM.yyyy}.",
                          $"{caterer.BrandName} needs {caterer.LeadTimeDays} days' notice. The earliest date is {earliest:dd.MM.yyyy}.");
            }

            if (date > today.AddDays(MaxDaysAhead))
            {
                return new("En fazla bir yıl sonrası için sipariş verebilirsiniz.", "Events can be booked up to one year ahead.");
            }

            if (caterer.ServedDistricts.Count > 0 && !caterer.ServedDistricts.Contains(district))
            {
                return new($"{caterer.BrandName}, {district} ilçesine hizmet vermiyor.", $"{caterer.BrandName} does not serve {district}.");
            }

            if (isBlocked)
            {
                return new($"{caterer.BrandName} {date:dd.MM.yyyy} tarihinde müsait değil.", $"{caterer.BrandName} is not available on {date:dd.MM.yyyy}.");
            }

            if (eventsThatDay >= caterer.MaxEventsPerDay)
            {
                return new($"{caterer.BrandName} için {date:dd.MM.yyyy} tarihinde yer kalmadı.", $"{caterer.BrandName} is fully booked on {date:dd.MM.yyyy}.");
            }

            return null;
        }
    }
}
