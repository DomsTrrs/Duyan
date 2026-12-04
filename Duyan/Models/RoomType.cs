using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Duyan.Models
{
    public class RoomType
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int room_type_id { get; set; }

        public int hotel_id { get; set; }

        [StringLength(100)]
        public required string type_name { get; set; }

        [StringLength(500)]
        public string? description { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 1000000)]
        public decimal base_rate { get; set; }

        [Range(1, 20)]
        public int max_occupancy { get; set; } = 2;

        [StringLength(500)]
        public string? amenities { get; set; }
    }
}