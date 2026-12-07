using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class HotelController : BaseController
    {
        public HotelController(ApplicationDbContext context) : base(context) { }

        // Same check used in PlatformAdminController
        private bool IsPlatformAdmin()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            return userId != null && role == "Platform Admin";
        }

        // GET: Hotel/Create
        // GET: Hotel/Create //not needed delete later
        public IActionResult Create()
        {
            if (!IsPlatformAdmin())
                return RedirectToAction("Login", "Account");

            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }

        // POST: Hotel/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(HotelManagementViewModel model)
        {
            if (!IsPlatformAdmin())
                return RedirectToAction("Login", "Account");

            var hotel_name = model.Hotel_name?.Trim();

            // Null checker
            if (string.IsNullOrWhiteSpace(hotel_name))
            {
                ModelState.AddModelError("Hotel_name", "Hotel name is required.");
            }

            // Checks for hotel name duplicates
            else if (await _context.Hotel.AnyAsync(h =>
                h.Hotel_name.ToLower() == hotel_name.ToLower()))
            {
                ModelState.AddModelError("Hotel_name", "Hotel name already exists.");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                    ?? "Please fill in all required fields.";

                return RedirectToAction("HotelManagement", "PlatformAdmin");
            }

            var hotel = new Hotel
            {
                Hotel_name = hotel_name,
                Address = model.Address,
                City = model.City,
                Contact_number = model.Contact_number,
                email = model.Hotel_Email,
                Check_in_time = model.Check_in_time,
                Check_out_time = model.Check_out_time,
                Policies = model.Policies,
                Amenities = model.Amenities,
                User_id = -1,   // placeholder until a manager is assigned
                Status = HotelStatus.Active,
                created_at = DateTime.UtcNow
            };

            _context.Hotel.Add(hotel);
            await _context.SaveChangesAsync();

            // LOG: after the save succeeds
            LogActivity($"Registered hotel {hotel.Hotel_name}");

            TempData["Success"] = $"{hotel.Hotel_name} was registered.";

            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }

        // POST: Hotel/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Hotel hotel)
        {
            if (!IsPlatformAdmin())
                return RedirectToAction("Login", "Account");

            // The form posts User_id only, not the whole User object,
            // so don't fail validation on it
            ModelState.Remove(nameof(Hotel.User));

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(hotel.Hotel_name))
            {
                TempData["Error"] = "Please fill in all required fields.";
                return RedirectToAction("HotelManagement", "PlatformAdmin");
            }

            // Only these statuses can be chosen in the Edit pop-up
            var allowedStatuses = new[]
            {
                HotelStatus.Active,
                HotelStatus.Suspended,
                HotelStatus.Deactivated
            };

            if (!allowedStatuses.Contains(hotel.Status))
            {
                TempData["Error"] = "Invalid hotel status.";
                return RedirectToAction("HotelManagement", "PlatformAdmin");
            }

            var hotel_name = hotel.Hotel_name.Trim();

            // Does another hotel already use this name?
            bool nameTaken = await _context.Hotel.AnyAsync(h =>
                h.Hotel_name.ToLower() == hotel_name.ToLower() &&
                h.Hotel_id != hotel.Hotel_id);

            if (nameTaken)
            {
                TempData["Error"] = "Hotel name already exists.";
                return RedirectToAction("HotelManagement", "PlatformAdmin");
            }

            // -1 means "no manager yet"; otherwise it must be an ACTIVE Hotel Manager of THIS hotel
            if (hotel.User_id != -1)
            {
                bool managerOk = await _context.User.AnyAsync(u =>
                    u.User_id == hotel.User_id &&
                    u.is_active == true &&
                    u.role == "Hotel Manager" &&
                    u.Hotel_id == hotel.Hotel_id);

                if (!managerOk)
                {
                    TempData["Error"] = "Please select a valid, active manager for this hotel.";
                    return RedirectToAction("HotelManagement", "PlatformAdmin");
                }
            }

            var dbHotel = await _context.Hotel.FindAsync(hotel.Hotel_id);

            if (dbHotel == null)
            {
                TempData["Error"] = "Hotel not found.";
                return RedirectToAction("HotelManagement", "PlatformAdmin");
            }

            dbHotel.Hotel_name = hotel_name;
            dbHotel.Address = hotel.Address;
            dbHotel.City = hotel.City;
            dbHotel.Contact_number = hotel.Contact_number;
            dbHotel.email = hotel.email;
            dbHotel.Check_in_time = hotel.Check_in_time;
            dbHotel.Check_out_time = hotel.Check_out_time;
            dbHotel.Policies = hotel.Policies;
            dbHotel.Amenities = hotel.Amenities;
            dbHotel.User_id = hotel.User_id;
            dbHotel.Status = hotel.Status;

            await _context.SaveChangesAsync();

            // LOG: after the save succeeds
            LogActivity($"Updated hotel {dbHotel.Hotel_name}");

            TempData["Success"] = $"{dbHotel.Hotel_name} was updated.";

            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }

        // POST: Hotel/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int Hotel_id)
        {
            if (!IsPlatformAdmin())
                return RedirectToAction("Login", "Account");

            // -1 means "no hotel yet"
            if (Hotel_id == -1)
            {
                TempData["Error"] = "This hotel cannot be deleted.";
                return RedirectToAction("HotelManagement", "PlatformAdmin");
            }

            var hotel = await _context.Hotel.FindAsync(Hotel_id);

            if (hotel == null)
            {
                TempData["Error"] = "Hotel not found.";
                return RedirectToAction("HotelManagement", "PlatformAdmin");
            }

            try
            {
                _context.Hotel.Remove(hotel);
                await _context.SaveChangesAsync();

                // LOG: inside the try, so it only runs if the delete succeeded
                LogActivity($"Deleted hotel {hotel.Hotel_name}");

                TempData["Success"] = $"{hotel.Hotel_name} was deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This hotel still has related records (users, rooms or reservations) and cannot be deleted. Set it to Deactivated instead.";
            }

            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }
    }
}