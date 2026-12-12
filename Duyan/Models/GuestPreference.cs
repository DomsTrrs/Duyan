using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class GuestPreference
    {
    [Key]
    public required int guest_id { get; set; }
    public required string preference { get; set; }
    public required string special_requests { get; set; }
    public required DateTime created_at { get; set; }

    }
}
