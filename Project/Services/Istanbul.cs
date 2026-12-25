namespace Project.Services
{
    /// <summary>Times are stored in UTC and shown in Istanbul time.</summary>
    public static class Istanbul
    {
        private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        public static DateTime ToIstanbul(this DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
    }
}
