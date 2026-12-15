using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class PaymentMethod
    {
        [Key]
        public int payment_method_id { get; set; }

        [Required]
        [StringLength(50)]
        public required string method_name { get; set; }

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public static class PaymentMethodIds
    {
        public const int Cash = 1;
        public const int Card = 2;
        public const int BankTransfer = 3;
    }
}