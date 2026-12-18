using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class GuestPreferenceEditViewModel
    {
        [Range(1, int.MaxValue)]
        public int guest_id { get; set; }

        [Range(1, int.MaxValue)]
        public int reservation_id { get; set; }

        [StringLength(1000)]
        public string preference { get; set; } = string.Empty;

        [StringLength(2000)]
        public string special_requests { get; set; } = string.Empty;
    }
}
