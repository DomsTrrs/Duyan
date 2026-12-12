using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Duyan.Models
{
    public class Room
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int room_id { get; set; }

        public int hotel_id { get; set; }

        [StringLength(20)]
        public required string room_number { get; set; }

        // The connection to the room type
        public required int room_type_id { get; set; }

        [ForeignKey(nameof(room_type_id))]
        public required RoomType RoomType { get; set; }

        public string status { get; set; } = RoomStatus.Ready;
    }

    public static class RoomStatus
    {
        public const string Ready = "Ready";
        public const string Occupied = "Occupied";
        public const string Cleaning = "Cleaning";
        public const string UnderMaintenance = "Under Maintenance";

        public static readonly string[] All = { Ready, Occupied, Cleaning, UnderMaintenance };
    }
}