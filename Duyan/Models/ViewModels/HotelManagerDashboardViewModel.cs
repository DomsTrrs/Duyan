namespace Duyan.Models.ViewModels
{
    public class HotelManagerDashboardViewModel
    {
        public CheckInViewModel CheckIn { get; set; } = new();
        public CheckOutViewModel CheckOut { get; set; } = new();
    }
}