using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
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

        // GET: Room  (the Room Management page)
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            var vm = new RoomManagementViewModel
            {
                RoomTypes = await _context.RoomType
                    .Where(t => t.hotel_id == hid)
                    .OrderBy(t => t.type_name)
                    .ToListAsync(),
                Rooms = await _context.Room
                    .Include(r => r.RoomType)
                    .Where(r => r.hotel_id == hid)
                    .OrderBy(r => r.room_number)
                    .ToListAsync()
            };

            return View(vm);
        }

        // POST: Room/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("room_number,room_type_id,status")] Room model)
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.room_number))
            {
                TempData["Error"] = "Please fill in all required room details.";
                return RedirectToAction(nameof(Index));
            }

            if (!RoomStatus.All.Contains(model.status))
            {
                TempData["Error"] = "Invalid room status.";
                return RedirectToAction(nameof(Index));
            }

            var number = model.room_number.Trim();

            // The room type must belong to this hotel
            bool typeOk = await _context.RoomType
                .AnyAsync(t => t.room_type_id == model.room_type_id && t.hotel_id == hid);
            if (!typeOk)
            {
                TempData["Error"] = "Please choose a valid room type.";
                return RedirectToAction(nameof(Index));
            }

            // Room number must be unique inside this hotel
            bool numberTaken = await _context.Room
                .AnyAsync(r => r.hotel_id == hid && r.room_number.ToLower() == number.ToLower());
            if (numberTaken)
            {
                TempData["Error"] = $"Room {number} already exists.";
                return RedirectToAction(nameof(Index));
            }

            _context.Room.Add(new Room
            {
                hotel_id = hid,
                room_number = number,
                room_type_id = model.room_type_id,
                status = model.status
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Room {number} was added.";
            return RedirectToAction(nameof(Index));
        }
    }
}