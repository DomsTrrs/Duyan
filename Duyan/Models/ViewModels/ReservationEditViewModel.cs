using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class ReservationEditViewModel
    {
        public int reservation_id { get; set; }
        public int room_id { get; set; }
        public int reservation_status_id { get; set; }
        public DateTime check_in_date { get; set; }
        public DateTime check_out_date { get; set; }

        [Required] public string first_name { get; set; } = "";
        [Required] public string last_name { get; set; } = "";
        [Required, EmailAddress] public string email { get; set; } = "";
        [Required] public string contact_number { get; set; } = "";
        [Required] public string address { get; set; } = "";
    }
}