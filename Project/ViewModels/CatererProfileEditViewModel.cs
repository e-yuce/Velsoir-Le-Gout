using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Project.ViewModels
{
    public class CatererProfileEditViewModel
    {
        [Required]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [StringLength(30)]
        [RegularExpression(@"^[0-9+\-\s()]*$", ErrorMessage = "Phone can only contain numbers and common phone symbols.")]
        public string? Phone { get; set; }

        [Required]
        [StringLength(150)]
        public string BrandName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(300)]
        public string? Address { get; set; }

        [Range(-90, 90)]
        public decimal? Latitude { get; set; }

        [Range(-180, 180)]
        public decimal? Longitude { get; set; }

        public string? ProfileImagePath { get; set; }

        public IFormFile? ProfileImageFile { get; set; }

        public string GoogleMapsApiKey { get; set; } = string.Empty;
    }
}