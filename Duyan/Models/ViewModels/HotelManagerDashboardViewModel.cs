namespace Duyan.Models.ViewModels
{
    public class HotelManagerDashboardViewModel: RoomManagementViewModel
    {
        // Scheduled for today (reservation dates)
        public int ArrivalsToday { get; set; }
        public int DeparturesToday { get; set; }

        // Actually done today (timestamps)
        public int CheckInsToday { get; set; }
        public int CheckOutsToday { get; set; }
        public int CancellationsToday { get; set; }
        public decimal RevenueToday { get; set; }
        public CheckInViewModel CheckIn { get; set; } = new();
        public CheckOutViewModel CheckOut { get; set; } = new();
        // Monday to Sunday of this week
        public List<DailyRevenue> WeekRevenue { get; set; } = new();
    }

    public class DailyRevenue
    {
        public string Label { get; set; } = "";
        public decimal Amount { get; set; }
    }
}