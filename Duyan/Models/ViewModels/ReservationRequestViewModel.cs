using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class ReservationRequestViewModel
    {
        // Phase 1: stay details
        [Range(1, int.MaxValue, ErrorMessage = "Please select a hotel.")]
        public int HotelId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime? CheckIn { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime? CheckOut { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a room type.")]
        public int RoomTypeId { get; set; }

        // Phase 2: guest details
        [Required]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        public string LastName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string ContactNumber { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Preferences { get; set; } = string.Empty;

        [StringLength(2000)]
        public string SpecialRequests { get; set; } = string.Empty;
    }
}
