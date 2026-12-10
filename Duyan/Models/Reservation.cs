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

        public int room_id { get; set; }

        [ForeignKey(nameof(room_id))]
        public Room? Room { get; set; }

        public DateTime check_in_date { get; set; }

        public DateTime check_out_date { get; set; }

        public int number_of_guests { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal total_cost { get; set; }

        public string status { get; set; } = ReservationStatus.Confirmed;

        // Filled in when the guest actually arrives / leaves
        public DateTime? actual_check_in { get; set; }

        public DateTime? actual_check_out { get; set; }

        // Filled in when the reservation is cancelled (used by the dashboard)
        public DateTime? cancelled_at { get; set; }

        public DateTime created_at { get; set; } = DateTime.Now;

        public List<Payment> Payments { get; set; } = new();
    }

    public static class ReservationStatus
    {
        public const string Confirmed = "Confirmed";
        public const string CheckedIn = "Checked-In";
        public const string CheckedOut = "Checked-Out";
        public const string Cancelled = "Cancelled";
    }
}