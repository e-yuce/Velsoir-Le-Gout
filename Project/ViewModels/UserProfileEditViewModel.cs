using System.ComponentModel.DataAnnotations;

namespace Project.ViewModels
{
    public class UserProfileEditViewModel
    {
        [Required]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [StringLength(30)]
        [RegularExpression(@"^[0-9+\-\s()]*$", ErrorMessage = "Phone can only contain numbers and common phone symbols.")]
        public string? Phone { get; set; }

        [StringLength(300)]
        public string? Address { get; set; }

        [Range(-90, 90)]
        public decimal? Latitude { get; set; }

        [Range(-180, 180)]
        public decimal? Longitude { get; set; }

        [Range(1, 500)]
        public decimal MaxDistanceKm { get; set; } = 50m;

        public string GoogleMapsApiKey { get; set; } = string.Empty;
    }
}