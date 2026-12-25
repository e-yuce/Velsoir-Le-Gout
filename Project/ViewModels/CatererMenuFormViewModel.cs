using System.ComponentModel.DataAnnotations;

namespace Project.ViewModels
{
    public class CatererMenuFormViewModel
    {
        public int? MenuItemId { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Range(1, 100000)]
        public decimal BasePrice { get; set; }

        [Required]
        [Range(1, 10000)]
        public int MinimumOrderQuantity { get; set; } = 15;

        [Required]
        [StringLength(700)]
        public string Description { get; set; } = string.Empty;

        public bool IsAvailable { get; set; } = true;

        public string? ExistingImagePath { get; set; }

        public IFormFile? ImageFile { get; set; }
    }
}