using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Duyan.Models
{
    public class Reservation
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int reservation_id { get; set; }

        public int guest_id { get; set; }

        [ForeignKey(nameof(guest_id))]
        public Guest? Guest { get; set; }

        public int room_id { get; set; }

        [ForeignKey(nameof(room_id))]
        public Room? Room { get; set; }

        // Reservation Type FK
        public int reservation_type_id { get; set; }

        [ForeignKey(nameof(reservation_type_id))]
        public ReservationType ReservationType { get; set; } = null!;

        // Reservation Status FK
        public int reservation_status_id { get; set; } = ReservationStatusIds.Confirmed;

        [ForeignKey(nameof(reservation_status_id))]
        public ReservationStatus ReservationStatus { get; set; } = null!;

        public DateTime check_in_date { get; set; }

        public DateTime check_out_date { get; set; }

        public int number_of_guests { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal total_cost { get; set; }

        public DateTime? actual_check_in { get; set; }

        public DateTime? actual_check_out { get; set; }

        public DateTime? cancelled_at { get; set; }

        public DateTime created_at { get; set; } = DateTime.Now;

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }
}