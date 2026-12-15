using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class CheckOutViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Choose a room.")]
        public int ReservationId { get; set; }

        [Range(0, 10000000)]
        public decimal Received { get; set; }

        [Range(0, 10000000)]
        public decimal AdditionalCharges { get; set; }

        [Required]
        public int PaymentMethodId { get; set; } = 1;

        // Display only
        public List<Reservation> Stays { get; set; } = new();
        public Dictionary<int, string> RoomNumbers { get; set; } = new();
        public Dictionary<int, string> GuestNames { get; set; } = new();
        public Dictionary<int, decimal> Balances { get; set; } = new();
    }
}