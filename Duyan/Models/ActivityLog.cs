using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class ActivityLog
    {
        [Key]
        public int Activity_id { get; set; }

        public string? Message { get; set; }

        public DateTime created_at { get; set; } = DateTime.UtcNow;
    }
}