namespace Project.ViewModels
{
    public class PaymentViewModel
    {
        public CartViewModel Cart { get; set; } = new CartViewModel();

        public EventDetailsViewModel Event { get; set; } = new EventDetailsViewModel();

        /// <summary>The first day every caterer in the cart could deliver, going by their notice period.</summary>
        public DateOnly EarliestDate { get; set; }

        public DateOnly LatestDate { get; set; }
    }
}
