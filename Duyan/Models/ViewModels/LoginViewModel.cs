using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class LoginViewModel
    {
        // Text box 1
        [Required(ErrorMessage = "Username is required.")]
        [Display(Name = "Username")]
        public string Username   { get; set; } = string.Empty;

        // Text box 2
        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        // Message shown after the Login button is clicked
        public string Message { get; set; } = string.Empty;

        // Login button logic
        public bool Login_A()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                Message = "Please enter your username and password.";
                return false;
            }

            // TODO: replace with a real database check using hashed passwords.
            if (Username == "admin" && Password == "password123")
            {
                Message = "Login successful.";
                return true;
            }

            Message = "Invalid username or password.";
            return false;
        }
    }
}