using System.ComponentModel.DataAnnotations;

namespace Project.ViewModels
{
    /// <summary>The rules for choosing a password, shared by registering and resetting.</summary>
    public abstract class NewPasswordViewModel
    {
        [Required]
        [DataType(DataType.Password)]
        [MinLength(10, ErrorMessage = "Password must be at least 10 characters.")]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).{10,}$",
            ErrorMessage = "Password must include uppercase, lowercase, number, and symbol."
        )]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
