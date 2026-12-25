using System.ComponentModel.DataAnnotations;
using Project.Services;

namespace Project.ViewModels
{
    public class AvailabilityViewModel : IValidatableObject
    {
        [Range(1, BookingRules.MaxEventsPerDay)]
        [Display(Name = "Events per day")]
        public int MaxEventsPerDay { get; set; }

        [Range(0, BookingRules.MaxLeadTimeDays)]
        [Display(Name = "Notice you need, in days")]
        public int LeadTimeDays { get; set; }

        /// <summary>Empty means the whole of Ankara.</summary>
        public List<string> ServedDistricts { get; set; } = [];

        public List<DateOnly> BlockedDates { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ServedDistricts.Any(d => !Districts.Ankara.Contains(d)))
            {
                yield return new ValidationResult("Choose districts in Ankara.", [nameof(ServedDistricts)]);
            }
        }
    }
}
