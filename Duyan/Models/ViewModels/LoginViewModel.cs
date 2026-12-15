using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Username is required.")]
        [Display(Name = "Username")]
        public string Username   { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        // Message shown after the Login button is clicked
        public string Message { get; set; } = string.Empty;


        public List<Hotel> Hotel { get; set; } = new();
        public List<RoomType> RoomType { get; set; } = new();

        // Login button logic
        public bool Login_A()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                Message = "Please enter your username and password.";
                return false;
            }

            Message = "Invalid username or password.";
            return false;
        }
    }
}