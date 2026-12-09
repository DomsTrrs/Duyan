namespace Duyan.Models.ViewModels
{
    public class PlatformDashboardViewModel
    {
        public List<ActivityLog> RecentActivity { get; set; } = new();
        public int RegisteredHotels { get; set; }
        public int ActiveHotels { get; set; }
        public int SuspendedOrDeactivated { get; set; }
        public int HotelAdministrators { get; set; }
        public int HotelStaff { get; set; }
        public List<Hotel> LatestHotels { get; set; } = new();
        public List<User> Accounts { get; set; } = new();
        public List<Hotel> Hotels { get; set; } = new();
    }
}