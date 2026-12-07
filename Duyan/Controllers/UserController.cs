using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class UserController : BaseController
    {

        public UserController(ApplicationDbContext context) : base(context) { }

        // Builds  hotels (placeholder hotel -1 is hidden).
        // Call this before ANY the dropdown of ACTIVEreturn View(...) that shows the sign-up form.
        private async Task LoadActiveHotelsAsync(int? selectedId = null)
        {
            var hotels = await _context.Hotel
                .Where(h => h.Status == HotelStatus.Active && h.Hotel_id != -1)
                .OrderBy(h => h.Hotel_name)
                .ToListAsync();

            ViewBag.Hotels = new SelectList(hotels, "Hotel_id", "Hotel_name", selectedId);
        }

        public async Task<IActionResult> Index()  //CHANGABLE MORE ON FOR PLATFORM ADMIN MANAGING AND DELETING USERS
        {
            var users = await _context.User.ToListAsync();
            return View(users);
        }

        // Sends the admin back to the Hotel Management page with a message
        private IActionResult BackToHotelManagement(string? error = null, string? success = null)
        {
            if (error != null) TempData["Error"] = error;
            if (success != null) TempData["Success"] = success;
            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }

        // GET: UserController/Create
        // (The Register Hotel Manager modal lives on the Hotel Management page.)
        [HttpGet]
        public IActionResult Create()
        {
            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }

        // POST: UserController/Create  (Register Hotel Manager modal)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SignUpViewModel model)
        {

            if (!ModelState.IsValid)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));

                return RedirectToAction("HotelManagement", "PlatformAdmin", new { error = firstError ?? "Please fill in all required fields." });
            }

            // The chosen hotel must be a real, active hotel (stops tampered form values)
            bool hotelOk = await _context.Hotel.AnyAsync(h =>
                h.Hotel_id == model.Hotel_id &&
                h.Status == HotelStatus.Active &&
                h.Hotel_id != -1);

            if (!hotelOk)
            {
                return RedirectToAction("HotelManagement", "PlatformAdmin", new { error = "Please select a valid, active hotel." });
            }

            var email = model.Email.Trim().ToLower();
            var username = model.Username.Trim().ToLower();

            //Check if Username already exists
            if (await _context.User.AnyAsync(u => u.Username == username))
            {
                return RedirectToAction("HotelManagement", "PlatformAdmin", new { error = "Username already exists." });
            }

            //Check if Email already exists
            if (await _context.User.AnyAsync(u => u.Email == email))
            {
                return RedirectToAction("HotelManagement", "PlatformAdmin", new { error = "Email already exists." });
            }

            // The user is created HERE
            var user = new User
            {
                Hotel_id = model.Hotel_id,
                First_name = model.First_name,
                Last_name = model.Last_name,
                Username = model.Username,
                Email = email,
                Password_hash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                role = model.Role,
                is_active = true
            };

            _context.User.Add(user);
            await _context.SaveChangesAsync();

            // LOG: after the save succeeds
            LogActivity($"Registered hotel manager {user.First_name} {user.Last_name}");

            return RedirectToAction("Dashboard", "PlatformAdmin", new { success = $"Manager account \"{model.Username}\" was created." });
        }

        // GET: UserController/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            // FIX: load the user so the form isn't empty
            var user = await _context.User.FindAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            await LoadActiveHotelsAsync(user.Hotel_id);
            return RedirectToAction("Dashboard", "PlatformAdmin", new { editManagerId = user.User_id });
        }

        // POST: UserController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User user)
        {
            // Password isn't part of this form, don't fail validation because of it
            ModelState.Remove(nameof(Models.User.Password_hash));

            // Load the dropdown first so it exists on every return below
            await LoadActiveHotelsAsync(user.Hotel_id);

            var email = user.Email.Trim().ToLower();

            // Check if email belongs to another user
            var existingUser = await _context.User
                .FirstOrDefaultAsync(u =>
                    u.Email == email &&
                    u.User_id != user.User_id);

            if (existingUser != null)
            {
                TempData["Error"] = "Email already exists.";
                return RedirectToAction("Dashboard", "PlatformAdmin", new { editManagerId = user.User_id });
            }

            // Platform Admins have no hotel (-1); everyone else needs a valid, active hotel
            if (user.role != "Platform Admin")
            {
                bool hotelOk = await _context.Hotel.AnyAsync(h =>
                    h.Hotel_id == user.Hotel_id &&
                    h.Status == HotelStatus.Active &&
                    h.Hotel_id != -1);

                if (!hotelOk)
                {
                    ModelState.AddModelError("Hotel_id", "Please select a valid, active hotel.");
                }
            }

            if (ModelState.IsValid)
            {
                // FIX: update the real record field by field instead of _context.User.Update(user),
                // which overwrote Password_hash with an empty value.
                var dbUser = await _context.User.FindAsync(user.User_id);

                if (dbUser == null)
                {
                    return NotFound();
                }

                dbUser.First_name = user.First_name;
                dbUser.Last_name = user.Last_name;
                dbUser.Username = user.Username;
                dbUser.Email = email;
                dbUser.role = user.role;
                dbUser.Hotel_id = user.role == "Platform Admin" ? -1 : user.Hotel_id;
                dbUser.is_active = user.is_active;

                await _context.SaveChangesAsync();

                // LOG: after the save succeeds
                LogActivity($"Updated account of {dbUser.First_name} {dbUser.Last_name}");

                TempData["Success"] = "Account updated.";
                return RedirectToAction("Dashboard", "PlatformAdmin");
            }

            // A redirect drops ModelState, so pass the error messages with TempData
            TempData["Error"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
            return RedirectToAction("Dashboard", "PlatformAdmin", new { editManagerId = user.User_id });
        }


        // POST: UserController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.User.FindAsync(id);

            if (user == null || user.User_id <= 0)   // never delete the -1 placeholder user
            {
                TempData["Error"] = "Account not found.";
                return RedirectToAction("Dashboard", "PlatformAdmin");
            }

            // LOG: keep the name now, before the user is removed
            var deletedName = $"{user.First_name} {user.Last_name}";

            // Hotels managed by this user go back to "no manager" (-1, the DB has no NULLs)
            var hotels = await _context.Hotel.Where(h => h.User_id == id).ToListAsync();
            foreach (var hotel in hotels)
            {
                hotel.User_id = -1;
            }

            _context.User.Remove(user);
            await _context.SaveChangesAsync();

            // LOG: after the save succeeds
            LogActivity($"Deleted account of {deletedName}");

            TempData["Success"] = "Account deleted.";
            return RedirectToAction("Dashboard", "PlatformAdmin");
        }
    }
}