using Duyan.Data;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class HotelManagerController : BaseController
    {
        // Must match the role text your login saves in the session for hotel managers
        private const string ManagerRole = "Hotel Manager";

        public HotelManagerController(ApplicationDbContext context) : base(context) { }

        private bool IsManager()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");
            return userId != null && role == ManagerRole;
        }

        // The logged-in manager's hotel id, or null if not a manager or no real hotel
        private async Task<int?> GetHotelIdAsync()
        {
            if (!IsManager())
            {
                return null;
            }

            var userId = HttpContext.Session.GetInt32("UserId");

            var hotelId = await _context.User
                .Where(u => u.User_id == userId)
                .Select(u => (int?)u.Hotel_id)
                .FirstOrDefaultAsync();

            if (hotelId > 0)
            {
                return hotelId;
            }

            return null;
        }

        // GET: HotelManager/Dashboard
        // GET: HotelManager/Dashboard
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            var rooms = await _context.Room
                .Include(r => r.RoomType)
                .Where(r => r.hotel_id == hid)
                .OrderBy(r => r.room_number)
                .ToListAsync();
            var roomIds = rooms.Select(r => r.room_id).ToList();

            var reservations = await _context.Reservation
                .Where(x => roomIds.Contains(x.room_id) && x.status != "Cancelled" && x.status != "Checked-Out")
                .ToListAsync();

            var stays = reservations.Where(x => x.status == "Checked-In").OrderBy(x => x.check_out_date).ToList();
            var stayIds = stays.Select(x => x.reservation_id).ToList();

            var payments = await _context.Payment
                .Where(p => stayIds.Contains(p.reservation_id) && p.payment_status == "Verified")
                .ToListAsync();

            var vm = new HotelManagerDashboardViewModel
            {
                CheckIn = new CheckInViewModel
                {
                    Rooms = rooms,
                    BookedFrom = reservations
                        .Where(x => x.check_out_date > DateTime.Today)
                        .GroupBy(x => x.room_id)
                        .ToDictionary(g => g.Key, g => g.Min(x => x.check_in_date))
                },
                CheckOut = new CheckOutViewModel
                {
                    Stays = stays,
                    RoomNumbers = rooms.ToDictionary(r => r.room_id, r => r.room_number),
                    GuestNames = await _context.Guest
                        .Where(g => g.hotel_id == hid)
                        .ToDictionaryAsync(g => g.Guest_Id, g => g.first_name + " " + g.last_name),
                    Balances = stays.ToDictionary(x => x.reservation_id,
                        x => x.total_cost - payments.Where(p => p.reservation_id == x.reservation_id).Sum(p => p.amount))
                }
            };

            return View("HotelManagerDashboard", vm);
        }

        // GET: HotelManager/RoomManagement
        [HttpGet]
        public async Task<IActionResult> RoomManagement()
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
    }
}