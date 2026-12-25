using System.ComponentModel.DataAnnotations;

namespace Project.ViewModels
{
    public class RegisterViewModel : NewPasswordViewModel
    {
        [Required]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [StringLength(30)]
        [RegularExpression(@"^[0-9+\-\s()]*$", ErrorMessage = "Phone can only contain numbers and common phone symbols.")]
        public string? Phone { get; set; }

        [Required]
        public int RoleId { get; set; }

        public string? Website { get; set; }
    }
}