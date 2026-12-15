namespace Duyan.Models.ViewModels
{
    public class ReservationManagementViewModel
    {
        public List<Reservation> Reservation { get; set; } = new();
        public List<Room> Room { get; set; } = new();

        public List<RoomType> RoomTypes { get; set; } = new();
    }
}
