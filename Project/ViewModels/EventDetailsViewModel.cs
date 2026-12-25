using System.ComponentModel.DataAnnotations;
using Project.Services;

namespace Project.ViewModels
{
    /// <summary>When and where the event is, in Istanbul time, and who the caterer should call.</summary>
    public class EventDetailsViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Choose the event date.")]
        public DateOnly? Date { get; set; }

        [Required(ErrorMessage = "Choose the start time.")]
        public TimeOnly? Time { get; set; }

        [Required(ErrorMessage = "Choose the district.")]
        public string? District { get; set; }

        [Required(ErrorMessage = "Enter the event address.")]
        [StringLength(300)]
        public string? Address { get; set; }

        [Required(ErrorMessage = "Enter a contact name.")]
        [StringLength(150)]
        [Display(Name = "Contact name")]
        public string? ContactName { get; set; }

        [Required(ErrorMessage = "Enter a contact phone number.")]
        [StringLength(30)]
        [RegularExpression(@"^\+?[0-9][0-9 ()\-]{8,}$", ErrorMessage = "Enter a valid phone number.")]
        [Display(Name = "Contact phone")]
        public string? ContactPhone { get; set; }

        [StringLength(1000)]
        public string? Notes { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Districts.Ankara.Contains(District))
            {
                yield return new ValidationResult("Choose a district in Ankara.", [nameof(District)]);
            }
        }
    }
}
