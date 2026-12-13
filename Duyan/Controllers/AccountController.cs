using Duyan.Models.ViewModels;
using Duyan.Services;
using Duyan.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Duyan.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly BookingService _bookingService;

        public AccountController(IAuthenticationService authenticationService, BookingService bookingService)
        {
            _authenticationService = authenticationService;
            _bookingService = bookingService;

        }

        // GET: Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            var model = new LoginViewModel();
            _bookingService.LoadBookingLists(model);
            return View(model);
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _bookingService.LoadBookingLists(model);   
                return View(model);
            }

            var user = await _authenticationService.AuthenticateAsync(
                model.Username,
                model.Password
            );

            if (user == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid username or password."
                );

                _bookingService.LoadBookingLists(model);
                return View(model);
            }

            //role checker
            if (user.role != "Platform Admin" && user.role != "Hotel Manager" && user.role != "Hotel Staff")
            {
                ModelState.AddModelError(
                    string.Empty, "Your account role is not recognized."
                );

                _bookingService.LoadBookingLists(model); 
                return View(model);
            }

            // Store user information in Session.
            HttpContext.Session.SetInt32("UserId", user.User_id);
            HttpContext.Session.SetString("FullName", $"{user.First_name} {user.Last_name}");
            HttpContext.Session.SetString("Role", user.role);
            HttpContext.Session.SetString("HotelId",user.Hotel_id?.ToString() ?? string.Empty);

            // Redirect based on the user's role.
            switch (user.role)
            {
                case "Platform Admin":
                    return RedirectToAction("Dashboard", "PlatformAdmin");

                case "Hotel Manager":
                    return RedirectToAction("Dashboard", "HotelManager");

                case "Hotel Staff":
                    return RedirectToAction("Hotel_Staff", "HotelStaff");

                default:
                    HttpContext.Session.Clear();
                    return RedirectToAction("Login");
            }
        }

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction("Login");
        }
    }
}