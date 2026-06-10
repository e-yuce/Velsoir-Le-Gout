using System.ComponentModel.DataAnnotations;

namespace Project.ViewModels
{
    public class UserLocationViewModel
    {
        [Required]
        [StringLength(300)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [Range(1, 200)]
        public decimal MaxDistanceKm { get; set; } = 50;

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public string? Message { get; set; }
    }
}