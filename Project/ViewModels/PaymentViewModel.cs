using System.ComponentModel.DataAnnotations;

namespace Project.ViewModels
{
    public class PaymentViewModel
    {
        public CartViewModel Cart { get; set; } = new CartViewModel();

        [Required]
        [StringLength(100)]
        public string CardHolderName { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^[0-9 ]{16,19}$", ErrorMessage = "Card number must contain 16 digits.")]
        public string CardNumber { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^(0[1-9]|1[0-2])\/[0-9]{2}$", ErrorMessage = "Expiry date must be in MM/YY format.")]
        public string ExpiryDate { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^[0-9]{3}$", ErrorMessage = "CVV must be 3 digits.")]
        public string Cvv { get; set; } = string.Empty;
    }
}