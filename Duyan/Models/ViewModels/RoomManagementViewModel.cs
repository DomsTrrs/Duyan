using Duyan.Models;

namespace Duyan.Models.ViewModels
{
    public class RoomManagementViewModel
    {
        public List<RoomType> RoomTypes { get; set; } = new();

        public List<Room> Rooms { get; set; } = new();

        public List<RoomStatus> RoomStatuses { get; set; } = new(); 

    }
}