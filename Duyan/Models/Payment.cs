
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Duyan.Models
{
    public class Payment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int payment_id { get; set; }

        public int reservation_id { get; set; }

        [ForeignKey(nameof(reservation_id))]
        public Reservation? Reservation { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal amount { get; set; }

        // Payment Method FK
        public int payment_method_id { get; set; }

        [ForeignKey(nameof(payment_method_id))]
        public PaymentMethod PaymentMethod { get; set; } = null!;

        public DateTime payment_date { get; set; } = DateTime.Now;

        // Payment Status FK
        public int payment_status_id { get; set; }

        [ForeignKey(nameof(payment_status_id))]
        public PaymentStatus PaymentStatus { get; set; } = null!;
    }
}
