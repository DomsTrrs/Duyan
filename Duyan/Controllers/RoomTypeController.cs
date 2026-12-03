using Duyan.Data;
using Duyan.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class RoomTypeController : Controller
    {
        private readonly ApplicationDbContext _context;

        // Must match the role text your login saves in the session for hotel managers
        private const string ManagerRole = "Hotel Manager";

        public RoomTypeController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<int?> GetHotelIdAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");
            if (userId == null || role != ManagerRole) return null;

            return await _context.User
                .Where(u => u.User_id == userId.Value)
                .Select(u => (int?)u.Hotel_id)
                .FirstOrDefaultAsync();
        }

        // POST: RoomType/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("type_name,description,base_rate,max_occupancy,amenities")] RoomType model)
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.type_name))
            {
                TempData["Error"] = "Please check the room type details (rate must be 0 or more, capacity 1 to 20).";
                return RedirectToAction("Index", "Room");
            }

            var name = model.type_name.Trim();

            // Type name must be unique inside this hotel
            bool nameTaken = await _context.RoomType
                .AnyAsync(t => t.hotel_id == hid && t.type_name.ToLower() == name.ToLower());
            if (nameTaken)
            {
                TempData["Error"] = $"A room type named \"{name}\" already exists.";
                return RedirectToAction("Index", "Room");
            }

            _context.RoomType.Add(new RoomType
            {
                hotel_id = hid,
                type_name = name,
                description = model.description?.Trim(),
                base_rate = model.base_rate,
                max_occupancy = model.max_occupancy,
                amenities = model.amenities?.Trim()
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Room type \"{name}\" was added.";
            return RedirectToAction("Index", "Room");
        }
    }
}