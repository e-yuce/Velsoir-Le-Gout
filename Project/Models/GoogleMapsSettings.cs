namespace Project.Models
{
    public class GoogleMapsSettings
    {
        public string ApiKey { get; set; } = string.Empty;

        public double DefaultMaxDistanceKm { get; set; } = 50;
    }
}