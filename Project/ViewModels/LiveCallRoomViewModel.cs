namespace Project.ViewModels
{
    public class LiveCallRoomViewModel
    {
        public int OrderId { get; set; }

        public string RoomName { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string UserRole { get; set; } = string.Empty;

        public string CustomerName { get; set; } = string.Empty;

        public string CatererNames { get; set; } = string.Empty;

        public string OrderStatus { get; set; } = string.Empty;

        public string PaymentStatus { get; set; } = string.Empty;
    }
}