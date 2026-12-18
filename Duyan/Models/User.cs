using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Duyan.Models
{
    public class User
    {
        [Key]
        public int User_id { get; set; }

        public int? Hotel_id { get; set; }

        public int role_id { get; set; }
        [ForeignKey(nameof(role_id))]
        public Role? Role { get; set; }

        [ForeignKey("Hotel_id")]
        public Hotel? Hotel { get; set; }

        public required string First_name { get; set; }

        public required string Last_name { get; set; }

        public required string Username { get; set; }

        public required string Email { get; set; }

        public required string Password_hash { get; set; }

        [NotMapped]
        public string role
        {
            get => role_id switch { Roles.PlatformAdminId => Roles.PlatformAdmin, Roles.HotelManagerId => Roles.HotelManager, Roles.HotelStaffId => Roles.HotelStaff, _ => string.Empty };
            set => role_id = Roles.Normalize(value) switch
            {
                Roles.PlatformAdmin => Roles.PlatformAdminId,
                Roles.HotelManager => Roles.HotelManagerId,
                Roles.HotelStaff => Roles.HotelStaffId,
                _ => 0
            };
        }

        public bool is_active { get; set; } = true;

        public DateTime created_at { get; set; } = DateTime.UtcNow;
    }
}
