using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Project.ViewModels
{
    public class AdminMenuEditViewModel
    {
        public int MenuItemId { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 1000000)]
        public decimal BasePrice { get; set; }

        [Required]
        [Range(1, 10000)]
        public int MinimumOrderQuantity { get; set; }

        [Required]
        public int CatererProfileId { get; set; }

        public bool IsAvailable { get; set; }

        public string? ExistingImagePath { get; set; }

        public IFormFile? ImageFile { get; set; }

        public List<SelectListItem> CatererOptions { get; set; } = new List<SelectListItem>();
    }
}