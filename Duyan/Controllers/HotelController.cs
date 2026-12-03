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


        public async Task<IActionResult> HotelManagement()
        {
            var hotels = await _context.Hotel
            .Include(h => h.User)
            .ToListAsync();

            return View(hotels);
        }

        // GET: Hotel/Create //not needed delete later
        public IActionResult Create()
        {
            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }

        /// POST: Hotel/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(HotelManagementViewModel model)
        {
            
            var hotel_name = model.Hotel_name.Trim();
            var username = model.Manager_username.Trim();
            

            //Modify validations later
            if (ModelState.IsValid)
            {
                if (await _context.Hotel.AnyAsync(h => h.Hotel_name.ToLower() == hotel_name.ToLower()))
                    ModelState.AddModelError("Hotel_name", "Hotel name already exists.");

                if (await _context.User.AnyAsync(u => u.Username == username))
                    ModelState.AddModelError("Manager_username", "Username already taken.");
            }

            if (!ModelState.IsValid)
            {
                // TODO: reload anything your HotelManagement view needs (e.g., the hotel list)
                return View("~/Views/PlatformAdmin/HotelManagement.cshtml", model);
            }

            var manager = new User  
            {
                First_name = model.Manager_first_name.Trim(),
                Last_name = model.Manager_last_name.Trim(),
                Username = username,
                Email = model.Manager_email,
                Password_hash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                role = "Hotel Manager",          
                Hotel_id = -1,
                is_active = true          
            };

            _context.User.Add(manager);
            await _context.SaveChangesAsync();

            var hotel = new Hotel
            {
                Hotel_name = model.Hotel_name,
                Address = model.Address,
                City = model.City,
                Contact_number = model.Contact_number,
                email = model.Hotel_Email,
                Check_in_time = model.Check_in_time,
                Check_out_time = model.Check_out_time,
                Policies = model.Policies,
                Amenities = model.Amenities,
                User_id = manager.User_id,
                Status = HotelStatus.Active,
                created_at = DateTime.UtcNow
            };
            _context.Hotel.Add(hotel);
            await _context.SaveChangesAsync();   

          
            manager.Hotel_id = hotel.Hotel_id;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{hotel_name} was registered with its manager account.";
            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }

   
        // POST: Hotel/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Hotel hotel)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(hotel.Hotel_name))
            {
                TempData["Error"] = "Please fill in all required fields.";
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

            var dbHotel = await _context.Hotel.FindAsync(hotel.Hotel_id);

            if (dbHotel == null)
            {
                return NotFound();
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

            await _context.SaveChangesAsync();

            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }

        // POST: Hotel/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int Hotel_id)
        {
            var hotel = await _context.Hotel.FindAsync(Hotel_id);

            if (hotel != null)
            {
                _context.Hotel.Remove(hotel);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("HotelManagement", "PlatformAdmin");
        }
    }
}