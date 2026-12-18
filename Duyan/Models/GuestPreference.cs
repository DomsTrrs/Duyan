using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class GuestPreference
    {
        [Key]
        public int guest_id { get; set; }
        [StringLength(1000)]
        public string preference { get; set; } = string.Empty;
        [StringLength(2000)]
        public string special_requests { get; set; } = string.Empty;
        public DateTime created_at { get; set; } = DateTime.Now;
        public Guest? Guest { get; set; }
    }
}
