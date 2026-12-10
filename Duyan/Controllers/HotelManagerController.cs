using Duyan.Data;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class HotelManagerController : Controller
    {
        // Must match the role text your login saves in the session for hotel managers
        private const string ManagerRole = "Hotel Manager";

        private readonly ApplicationDbContext _context;

        public HotelManagerController(ApplicationDbContext context)
        {
            _context = context;
        }

        private bool IsManager()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");
            return userId != null && role == ManagerRole;
        }

        // Returns the logged-in manager's hotel id (same way RoomController does it)
        private async Task<int?> GetHotelIdAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return null;

            return await _context.User
                .Where(u => u.User_id == userId.Value)
                .Select(u => (int?)u.Hotel_id)
                .FirstOrDefaultAsync();
        }

        // GET: HotelManager/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            if (!IsManager())
                return RedirectToAction("Login", "Account");

            var hotelId = await GetHotelIdAsync();
            if (hotelId == null)
                return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            var model = new HotelManagerDashboardViewModel
            {
                Rooms = await _context.Room
                    .Include(r => r.RoomType)
                    .Where(r => r.hotel_id == hid)
                    .OrderBy(r => r.room_number)
                    .ToListAsync()
            };

            return View("HotelManagerDashboard", model);
        }


        // GET: HotelManager/StaffManagement
        [HttpGet]
        public async Task<IActionResult> StaffManagement()
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            var accounts = await _context.User
                .Include(u => u.Hotel)
                .Where(u => u.role == "Hotel Staff" && u.Hotel_id == hid)
                .OrderBy(u => u.Last_name)
                .ToListAsync();

            return View(accounts);
        }

        // GET: HotelManager/RoomManagement
        public async Task<IActionResult> RoomManagement()
        {
            if (!IsManager())
                return RedirectToAction("Login", "Account");

            var hotelId = await GetHotelIdAsync();
            if (hotelId == null)
                return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            var model = new RoomManagementViewModel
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

            return View(model);
        }
    }
}