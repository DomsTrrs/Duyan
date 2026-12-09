// Models/ViewModels/EditManagerViewModel.cs
using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class EditHotelManagerViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50)]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50)]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email.")]
        [StringLength(100)]
        public string Email { get; set; } = "";

        [Display(Name = "Active")]
        public bool IsActive { get; set; }
    }
}