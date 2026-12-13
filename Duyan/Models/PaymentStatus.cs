using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class PaymentStatus
    {
        [Key]
        public int payment_status_id { get; set; }

        [Required]
        [StringLength(50)]
        public required string status_name { get; set; }

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public static class PaymentStatusIds
    {
        public const int Pending = 1;
        public const int Paid = 2;
    }
}