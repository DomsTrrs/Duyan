using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class ReservationStatus
    {
        [Key]
        public int reservation_status_id { get; set; }

        [Required]
        [StringLength(50)]
        public required string status_name { get; set; }

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }

    public static class ReservationStatusIds
    {
        public const int Confirmed = 1;
        public const int CheckedIn = 2;
        public const int CheckedOut = 3;
        public const int Cancelled = 4;
    }
}