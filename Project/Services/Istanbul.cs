namespace Project.Services
{
    /// <summary>Times are stored in UTC, and typed and shown in Istanbul time.</summary>
    public static class Istanbul
    {
        private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        public static DateTime ToIstanbul(this DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

        public static DateTime ToUtc(DateOnly date, TimeOnly time) => TimeZoneInfo.ConvertTimeToUtc(
            date.ToDateTime(time, DateTimeKind.Unspecified), Zone);

        public static DateOnly Today(TimeProvider clock) =>
            DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.ToIstanbul());
    }
}
