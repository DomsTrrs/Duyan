using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class HotelController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HotelController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Same check used in PlatformAdminController
        private bool IsPlatformAdmin()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");
            return userId != null && role == "Platform Admin";
        }

        private IActionResult BackToList()
            => RedirectToAction("HotelManagement", "PlatformAdmin");

        // GET: Hotel/Create
        public IActionResult Create()
        {
            return BackToList();
        }

        // POST: Hotel/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(HotelManagementViewModel model)
        {
            if (!IsPlatformAdmin())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please fill in all required hotel details.";
                return BackToList();
            }

            var hotel_name = model.Hotel_name.Trim();

            if (await _context.Hotel.AnyAsync(h => h.Hotel_name.ToLower() == hotel_name.ToLower()))
            {
                TempData["Error"] = "Hotel name already exists.";
                return BackToList();
            }

            var hotel = new Hotel
            {
                Hotel_name = hotel_name,
                Address = model.Address,
                City = model.City,
                Contact_number = model.Contact_number,
                email = model.email,
                Check_in_time = model.Check_in_time,
                Check_out_time = model.Check_out_time,
                Policies = model.Policies,
                Amenities = model.Amenities,
                Status = HotelStatus.Active,
                created_at = DateTime.UtcNow
            };

            _context.Hotel.Add(hotel);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{hotel.Hotel_name} was registered.";
            return BackToList();
        }

        // POST: Hotel/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Hotel hotel)
        {
            if (!IsPlatformAdmin())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(hotel.Hotel_name))
            {
                TempData["Error"] = "Please fill in all required fields.";
                return BackToList();
            }

            // Only these statuses can be chosen in the Edit pop-up
            var allowedStatuses = new[] { HotelStatus.Active, HotelStatus.Suspended, HotelStatus.Deactivated };
            if (!allowedStatuses.Contains(hotel.Status))
            {
                TempData["Error"] = "Invalid hotel status.";
                return BackToList();
            }

            var hotel_name = hotel.Hotel_name.Trim();

            // Does another hotel already use this name?
            bool nameTaken = await _context.Hotel.AnyAsync(h =>
                h.Hotel_name.ToLower() == hotel_name.ToLower() &&
                h.Hotel_id != hotel.Hotel_id);

            if (nameTaken)
            {
                TempData["Error"] = "Hotel name already exists.";
                return BackToList();
            }

            var dbHotel = await _context.Hotel.FindAsync(hotel.Hotel_id);

            if (dbHotel == null)
            {
                TempData["Error"] = "Hotel not found.";
                return BackToList();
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
            dbHotel.Status = hotel.Status;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"{dbHotel.Hotel_name} was updated.";
            return BackToList();
        }

        // POST: Hotel/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int Hotel_id)
        {
            if (!IsPlatformAdmin())
                return RedirectToAction("Login", "Account");

            var hotel = await _context.Hotel.FindAsync(Hotel_id);

            if (hotel == null)
            {
                TempData["Error"] = "Hotel not found.";
                return BackToList();
            }

            try
            {
                _context.Hotel.Remove(hotel);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"{hotel.Hotel_name} was deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This hotel still has related records (users, rooms or reservations) and cannot be deleted. Set it to Deactivated instead.";
            }

            return BackToList();
        }
    }
}