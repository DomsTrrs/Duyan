using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;


namespace Duyan.Controllers
{
    public class RoomController : Controller
    {
        private readonly ApplicationDbContext _context;

        // Must match the role text your login saves in the session for hotel managers
        private const string ManagerRole = "Hotel Manager";

        public RoomController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Returns the logged-in manager's hotel id, or null if nobody is logged in as a manager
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

        private IActionResult BackToRoomManagement(string? error = null,string? success = null)
        {
            if (error != null)
                TempData["Error"] = error;

            if (success != null)
                TempData["Success"] = success;

            return RedirectToAction("RoomManagement", "HotelManager");
        }

        // GET: Room  (the Room Management page)
        [HttpGet]
        public IActionResult RoomManagement()
        {
            return RedirectToAction("RoomManagement", "HotelManager");
        }

        // POST: Room/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Room model)
        {
            var hotelId = await GetHotelIdAsync();

            if (hotelId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return BackToRoomManagement(
                    error: "Invalid room information. Please check your inputs.");

            // Verify room type belongs to the logged-in hotel
            var roomType = await _context.RoomType.FirstOrDefaultAsync(t =>
                t.room_type_id == model.room_type_id &&
                t.hotel_id == hotelId.Value);

            if (roomType == null)
                return BackToRoomManagement(
                    error: "Please select a valid room type.");

            var roomNumber = model.room_number.Trim();

            // Check duplicate room number
            bool exists = await _context.Room.AnyAsync(r =>
                r.hotel_id == hotelId.Value &&
                r.room_number.ToLower() == roomNumber.ToLower());

            if (exists)
                return BackToRoomManagement(
                    error: "This room number already exists.");

            // Validate room status
            if (!_context.RoomStatus.Any(s => s.room_status_id == model.room_status_id))
                return BackToRoomManagement(
                    error: "Please select a valid room status.");

            model.hotel_id = hotelId.Value;
            model.room_number = roomNumber;

            _context.Room.Add(model);
            await _context.SaveChangesAsync();

            return BackToRoomManagement(success: "Room created successfully!");
        }

        // EDIT ROOM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Room model)
        {
            var hotelId = await GetHotelIdAsync();

            if (hotelId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return BackToRoomManagement(
                    error: "Invalid room information.");

            var room = await _context.Room.FirstOrDefaultAsync(r =>
                r.room_id == model.room_id &&
                r.hotel_id == hotelId.Value);

            if (room == null)
                return BackToRoomManagement(
                    error: "Room not found.");

            // Verify selected room type belongs to this hotel
            var roomType = await _context.RoomType.FirstOrDefaultAsync(t =>
                t.room_type_id == model.room_type_id &&
                t.hotel_id == hotelId.Value);

            if (roomType == null)
                return BackToRoomManagement(
                    error: "Please select a valid room type.");

            var roomNumber = model.room_number.Trim();

            // Check duplicate room number
            bool duplicate = await _context.Room.AnyAsync(r =>
                r.hotel_id == hotelId.Value &&
                r.room_id != model.room_id &&
                r.room_number.ToLower() == roomNumber.ToLower());

            if (duplicate)
                return BackToRoomManagement(
                    error: "Another room already uses this room number.");

            if (!_context.RoomStatus.Any(s => s.room_status_id == model.room_status_id))
                return BackToRoomManagement(
                    error: "Please select a valid room status.");

            room.room_number = roomNumber;
            room.room_type_id = model.room_type_id;
            room.room_status_id = model.room_status_id;

            await _context.SaveChangesAsync();

            return BackToRoomManagement(
                success: "Room updated successfully!");
        }

        // DELETE ROOM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hotelId = await GetHotelIdAsync();

            if (hotelId == null)
                return RedirectToAction("Login", "Account");

            var room = await _context.Room.FirstOrDefaultAsync(r =>
                r.room_id == id &&
                r.hotel_id == hotelId.Value);

            if (room == null)
                return BackToRoomManagement(
                    error: "Room not found.");

            var deletedRoomNumber = room.room_number;

            _context.Room.Remove(room);
            await _context.SaveChangesAsync();

            return BackToRoomManagement(
                success: "Room deleted successfully!");
        }
    }
}
