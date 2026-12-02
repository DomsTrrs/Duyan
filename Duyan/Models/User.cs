using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Duyan.Models
{
    public class User
    {
        [Key]
        public int User_id { get; set; }

        public int? Hotel_id { get; set; }

        [ForeignKey("Hotel_id")]
        public Hotel? Hotel { get; set; }

        public required string First_name { get; set; }

        public required string Last_name { get; set; }

        public required string Username { get; set; }

        public required string Email { get; set; }

        public required string Password_hash { get; set; }

        public required string role { get; set; }

        public bool is_active { get; set; } = true;

        public DateTime created_at { get; set; } = DateTime.UtcNow;
    }
}