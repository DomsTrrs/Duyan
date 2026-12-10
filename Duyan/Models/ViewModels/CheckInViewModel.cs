using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class CheckInViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Choose a room.")]
        public int RoomId { get; set; }

        [Required(ErrorMessage = "First name is required."), StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required."), StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required."), EmailAddress(ErrorMessage = "Invalid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Contact number is required.")]
        public string ContactNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required.")]
        public string Address { get; set; } = string.Empty;

        public DateTime CheckOutDate { get; set; }

        [Range(1, 20)]
        public int Guests { get; set; } = 1;

        [Range(0, 10000000)]
        public decimal AmountPaid { get; set; }

        [Required]
        public string PaymentMethod { get; set; } = "Cash";

        // Display only, filled by the Dashboard action (not posted back)
        public List<Room> Rooms { get; set; } = new();
        public Dictionary<int, DateTime> BookedFrom { get; set; } = new();
    }
}