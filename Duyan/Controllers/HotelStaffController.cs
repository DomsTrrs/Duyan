using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class HotelStaffController : BaseController
    {
        public HotelStaffController(ApplicationDbContext context) : base(context) { }

        private bool IsStaff() => HttpContext.Session.GetString("Role") == "Hotel Staff";

        private async Task<int?> GetHotelIdAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null || !IsStaff()) return null;

            int? hotelId = await _context.User
                .Where(u => u.User_id == userId.Value)
                .Select(u => u.Hotel_id)
                .FirstOrDefaultAsync();

            return hotelId > 0 ? hotelId : null;
        }

        private IActionResult ToLogin()
        {
            if (HttpContext.Session.GetInt32("UserId") == null)
                TempData["Error"] = "Please log in to continue.";
            else if (!IsStaff())
                TempData["Error"] = "Access denied. This page is for Hotel Staff only.";
            else
                TempData["Error"] = "Your account is not assigned to a hotel.";

            return RedirectToAction("Login", "Account");
        }

        private IQueryable<Reservation> HotelReservations(int hid) => _context.Reservation
            .Include(r => r.Guest).ThenInclude(g => g!.GuestPreference)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomStatus)
            .Include(r => r.ReservationStatus)
            .Include(r => r.ReservationType)
            .Where(r => r.Room!.hotel_id == hid);

        private Task<List<Room>> HotelRooms(int hid) => _context.Room
            .Include(r => r.RoomType)
            .Include(r => r.RoomStatus)
            .Where(r => r.hotel_id == hid)
            .OrderBy(r => r.room_number)
            .ToListAsync();

        // GET: HotelStaff/Hotel_Staff (dashboard)
        public async Task<IActionResult> Hotel_Staff()
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return ToLogin();
            var hid = hotelId.Value;
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var all = await HotelReservations(hid).OrderBy(r => r.check_in_date).ToListAsync();
            var rooms = await HotelRooms(hid);
            var stays = all.Where(r => r.reservation_status_id == ReservationStatusIds.CheckedIn).ToList();
            var stayIds = stays.Select(s => s.reservation_id).ToList();
            var paid = await _context.Payment
                .Where(p => p.payment_status_id == PaymentStatusIds.Paid
                         && stayIds.Contains(p.Reservation!.reservation_id))
                .Select(p => new { p.Reservation!.reservation_id, p.amount })
                .ToListAsync();

            bool IsToday(DateTime? d) => d >= today && d < tomorrow;
            var active = all.Where(r => r.reservation_status_id != ReservationStatusIds.Cancelled).ToList();

            return View("HotelStaffDashboard", new StaffDashboardViewModel
            {
                Rooms = rooms,
                Arrivals = all.Where(r => r.reservation_status_id == ReservationStatusIds.Confirmed).ToList(),
                Departures = all.Where(r => r.reservation_status_id == ReservationStatusIds.CheckedOut)
                                .OrderByDescending(r => r.check_out_date).ToList(),
                ArrivalsToday = active.Count(r => IsToday(r.check_in_date)),
                DeparturesToday = active.Count(r => IsToday(r.check_out_date)),
                CancellationsToday = all.Count(r => IsToday(r.cancelled_at)),
                CheckIn = new CheckInViewModel
                {
                    TodaysReservations = all
                        .Where(r => r.reservation_status_id == ReservationStatusIds.Confirmed && IsToday(r.check_in_date))
                        .OrderBy(r => r.Guest!.last_name).ToList()
                },
                CheckOut = new CheckOutViewModel
                {
                    Stays = stays,
                    RoomNumbers = rooms.ToDictionary(r => r.room_id, r => r.room_number),
                    GuestNames = stays.Select(s => s.Guest!).DistinctBy(g => g.Guest_Id)
                        .ToDictionary(g => g.Guest_Id, g => $"{g.first_name} {g.last_name}"),
                    Balances = stays.ToDictionary(s => s.reservation_id,
                        s => s.total_cost - paid.Where(p => p.reservation_id == s.reservation_id).Sum(p => p.amount))
                }
            });
        }

        // GET: HotelStaff/RoomManagement
        public async Task<IActionResult> RoomManagement()
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return ToLogin();
            return View(await HotelRooms(hotelId.Value));
        }

        // POST: HotelStaff/UpdateRoomStatus (the only room change staff can make here)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRoomStatus(int room_id, int room_status_id)
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return ToLogin();

            var room = await _context.Room.FirstOrDefaultAsync(r => r.room_id == room_id && r.hotel_id == hotelId.Value);
            var validStatus = await _context.RoomStatus.AnyAsync(s => s.room_status_id == room_status_id);

            if (room == null || !validStatus)
                TempData["Error"] = "Room or status not found.";
            else if (await _context.Reservation.AnyAsync(r => r.room_id == room_id
                         && r.reservation_status_id == ReservationStatusIds.CheckedIn))
                TempData["Error"] = $"Room {room.room_number} has a checked-in guest. Check them out first.";
            else
            {
                room.room_status_id = room_status_id;
                await _context.SaveChangesAsync();
                LogActivity($"Room {room.room_number} status updated by staff.");
                TempData["Success"] = $"Room {room.room_number} status updated.";
            }
            return RedirectToAction(nameof(RoomManagement));
        }

        // GET: HotelStaff/ReservationManagement
        public async Task<IActionResult> ReservationManagement()
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return ToLogin();
            var hid = hotelId.Value;

            return View(new ReservationManagementViewModel
            {
                Reservation = await HotelReservations(hid)
                    .OrderByDescending(r => r.check_in_date).ToListAsync(),
                Room = await HotelRooms(hid),
                RoomTypes = await _context.RoomType
                    .Where(t => t.hotel_id == hid)
                    .OrderBy(t => t.type_name)
                    .ToListAsync()
            });
        }
    }
}
