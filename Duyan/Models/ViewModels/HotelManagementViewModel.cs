
using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class HotelManagementViewModel
    {
        //Hotel details
        [Required(ErrorMessage = "Hotel name is required.")]
        public string Hotel_name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required.")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required.")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Contact number is required.")]
        public string Contact_number { get; set; } = string.Empty;

        [Required(ErrorMessage = "User is required.")]
        public int User_id { get; set; }
        //for hotel manager creation
        public User? User { get; set; } 

        [Required(ErrorMessage = "Hotel email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public string Hotel_Email { get; set; } = string.Empty;

        [Required]
        public TimeSpan Check_in_time { get; set; }

        [Required]
        public TimeSpan Check_out_time { get; set; }

        public string? Policies { get; set; }

        public string? Amenities { get; set; }

        //Manager details
        [Required(ErrorMessage = "First name is required.")]
        [Display(Name = "First name")]
        public string Manager_first_name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [Display(Name = "Last name")]
        public string Manager_last_name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Username is required.")]
        [Display(Name = "Username")]
        public string Manager_username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email")]
        public string Manager_email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
