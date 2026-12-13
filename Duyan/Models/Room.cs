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

        public int room_type_id { get; set; }

        [ForeignKey(nameof(room_type_id))]
        public RoomType? RoomType { get; set; }

        // Room Status FK
        public int room_status_id { get; set; }

        [ForeignKey(nameof(room_status_id))]
        public RoomStatus? RoomStatus { get; set; }

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}