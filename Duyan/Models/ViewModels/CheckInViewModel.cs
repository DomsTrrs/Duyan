    using System.ComponentModel.DataAnnotations;
using Duyan.Models;

namespace Duyan.Models.ViewModels
{
    public class CheckInViewModel
    {
        // The reservation picked in the Quick Check-In table
        [Range(1, int.MaxValue, ErrorMessage = "Please select a reservation.")]
        public int reservation_id { get; set; }

        // Today's reservations shown in the table
        public List<Reservation> TodaysReservations { get; set; } = new();
    }
}