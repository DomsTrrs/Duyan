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

        public string payment_method { get; set; } = "Cash";

        public DateTime payment_date { get; set; } = DateTime.Now;

        public string payment_status { get; set; } = PaymentStatus.Paid;
    }

    public static class PaymentStatus
    {
        public const string Paid = "Paid";
    }
}