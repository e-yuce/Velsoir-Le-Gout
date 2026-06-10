namespace Project.ViewModels
{
    public class GoogleMapsDistanceResult
    {
        public bool Success { get; set; }

        public double? DistanceKm { get; set; }

        public string? DistanceText { get; set; }

        public string? DurationText { get; set; }

        public string? ErrorMessage { get; set; }
    }
}