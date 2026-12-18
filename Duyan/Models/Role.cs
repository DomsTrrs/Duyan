using System.ComponentModel.DataAnnotations;

namespace Duyan.Models
{
    public class Role
    {
        [Key]
        public int role_id { get; set; }
        [Required, StringLength(30)]
        public string role_name { get; set; } = string.Empty;
        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
