using System.ComponentModel.DataAnnotations;

namespace Project.ViewModels
{
    public class VerifyTwoFactorViewModel
    {
        [Required]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Code must be 6 digits.")]
        public string Code { get; set; } = string.Empty;
    }
}