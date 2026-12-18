    using System.ComponentModel.DataAnnotations;
using Duyan.Models;

namespace Duyan.Models.ViewModels
{
    public class CheckInViewModel
    {
        // The reservation picked in the Quick Check-In table
        [Range(1, int.MaxValue, ErrorMessage = "Please select a reservation.")]
        public int reservation_id { get; set; }

        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(500)]
        public string address { get; set; } = string.Empty;


        // Today's reservations shown in the table
        public List<Reservation> TodaysReservations { get; set; } = new();
    }
}
