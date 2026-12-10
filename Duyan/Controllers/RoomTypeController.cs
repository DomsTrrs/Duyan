using Duyan.Data;
using Duyan.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class RoomTypeController : BaseController
    {
        // Must match the role text your login saves in the session for hotel managers
        private const string ManagerRole = "Hotel Manager";

        private const string InvalidMessage =
            "Please check the room type details (rate must be 0 or more, capacity 1 to 20).";

        public RoomTypeController(ApplicationDbContext context) : base(context) { }

        private async Task<int?> GetHotelIdAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");
            if (userId == null || role != ManagerRole) return null;

            var hotelId = await _context.User
                .Where(u => u.User_id == userId.Value)
                .Select(u => (int?)u.Hotel_id)
                .FirstOrDefaultAsync();

            return hotelId > 0 ? hotelId : null;
        }

        private IActionResult BackToRoomManagement(string? error = null, string? success = null)
        {
            if (error != null) TempData["Error"] = error;
            if (success != null) TempData["Success"] = success;
            return RedirectToAction("RoomManagement", "HotelManager");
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
                return BackToRoomManagement(error: InvalidMessage);

            var name = model.type_name.Trim();

            // Type name must be unique inside this hotel
            bool nameTaken = await _context.RoomType
                .AnyAsync(t => t.hotel_id == hid && t.type_name.ToLower() == name.ToLower());
            if (nameTaken)
                return BackToRoomManagement(error: $"A room type named \"{name}\" already exists.");

            _context.RoomType.Add(new RoomType
            {
                hotel_id = hid,
                type_name = name,
                description = model.description?.Trim() ?? string.Empty,
                base_rate = model.base_rate,
                max_occupancy = model.max_occupancy,
                amenities = model.amenities?.Trim() ?? string.Empty
            });
            await _context.SaveChangesAsync();

            LogActivity($"Added room type: {name}");

            return BackToRoomManagement(success: $"Room type \"{name}\" was added.");
        }

        // POST: RoomType/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [Bind("room_type_id,type_name,description,base_rate,max_occupancy,amenities")] RoomType model)
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.type_name))
                return BackToRoomManagement(error: InvalidMessage);

            var roomType = await _context.RoomType.FirstOrDefaultAsync(t =>
                t.room_type_id == model.room_type_id && t.hotel_id == hid);
            if (roomType == null)
                return BackToRoomManagement(error: "Room type not found.");

            var name = model.type_name.Trim();

            // Same unique-name rule as Create, ignoring this record
            bool nameTaken = await _context.RoomType.AnyAsync(t =>
                t.hotel_id == hid &&
                t.room_type_id != model.room_type_id &&
                t.type_name.ToLower() == name.ToLower());
            if (nameTaken)
                return BackToRoomManagement(error: $"A room type named \"{name}\" already exists.");

            roomType.type_name = name;
            roomType.description = model.description?.Trim() ?? string.Empty;
            roomType.base_rate = model.base_rate;
            roomType.max_occupancy = model.max_occupancy;
            roomType.amenities = model.amenities?.Trim() ?? string.Empty;
            await _context.SaveChangesAsync();

            LogActivity($"Updated room type: {name}");

            return BackToRoomManagement(success: $"Room type \"{name}\" was updated.");
        }

        // POST: RoomType/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            var roomType = await _context.RoomType.FirstOrDefaultAsync(t =>
                t.room_type_id == id && t.hotel_id == hid);
            if (roomType == null)
                return BackToRoomManagement(error: "Room type not found.");

            // Don't delete a type that rooms are still using
            bool hasRooms = await _context.Room.AnyAsync(r =>
                r.room_type_id == id && r.hotel_id == hid);
            if (hasRooms)
                return BackToRoomManagement(
                    error: "Cannot delete this room type because rooms are assigned to it.");

            var name = roomType.type_name;

            _context.RoomType.Remove(roomType);
            await _context.SaveChangesAsync();

            LogActivity($"Deleted room type: {name}");

            return BackToRoomManagement(success: $"Room type \"{name}\" was deleted.");
        }
    }
}