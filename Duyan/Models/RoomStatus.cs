using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class RoomStatus
    {
        [Key]
        public int room_status_id { get; set; }

        [Required]
        [StringLength(50)]
        public required string status_name { get; set; }

        public ICollection<Room> Rooms { get; set; } = new List<Room>();
    }

    public static class RoomStatusIds
    {
        public const int Ready = 1;
        public const int Occupied = 2;
        public const int Cleaning = 3;
        public const int UnderMaintenance = 4;
    }
}