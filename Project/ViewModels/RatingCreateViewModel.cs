using System.ComponentModel.DataAnnotations;

namespace Project.ViewModels
{
    public class RatingCreateViewModel
    {
        public int OrderId { get; set; }

        public int OrderItemId { get; set; }

        public int MenuItemId { get; set; }

        public int CatererProfileId { get; set; }

        public string MenuItemName { get; set; } = string.Empty;

        public string CatererName { get; set; } = string.Empty;

        [Required]
        [Range(1, 5, ErrorMessage = "Menu rating must be between 1 and 5.")]
        public int MenuRating { get; set; }

        [Required]
        [Range(1, 5, ErrorMessage = "Caterer rating must be between 1 and 5.")]
        public int CatererRating { get; set; }

        [StringLength(1000)]
        public string? Comment { get; set; }
    }
}