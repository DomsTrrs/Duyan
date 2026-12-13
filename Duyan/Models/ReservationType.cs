using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class ReservationType
    {
        [Key]
        public int reservation_type_id { get; set; }

        [Required]
        [StringLength(50)]
        public required string type_name { get; set; }

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }

    public static class ReservationTypeIds
    {
        public const int WalkIn = 1;
        public const int Online = 2;
    }
}