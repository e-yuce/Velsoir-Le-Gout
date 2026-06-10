namespace Project.ViewModels
{
    public class GeocodeResultViewModel
    {
        public bool Success { get; set; }

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public string? FormattedAddress { get; set; }

        public string? ErrorMessage { get; set; }
    }
}