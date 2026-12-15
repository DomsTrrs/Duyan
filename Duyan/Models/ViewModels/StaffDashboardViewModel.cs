namespace Duyan.Models.ViewModels
{
    public class StaffDashboardViewModel
    {
        public List<Room> Rooms { get; set; } = new();
        public List<Reservation> Arrivals { get; set; } = new();
        public List<Reservation> Departures { get; set; } = new();
        public int ArrivalsToday { get; set; }
        public int DeparturesToday { get; set; }
        public int CancellationsToday { get; set; }
        public CheckInViewModel CheckIn { get; set; } = null!;
        public CheckOutViewModel CheckOut { get; set; } = null!;
    }
}