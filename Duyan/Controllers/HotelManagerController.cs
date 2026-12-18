using Duyan.Data;
using Duyan.Models;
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

        // Returns the logged-in manager's hotel id (same way RoomController does it)
        private async Task<int?> GetHotelIdAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return null;

            var hotelId = await _context.User
                .Where(u => u.User_id == userId.Value)
                .Select(u => (int?)u.Hotel_id)
                .FirstOrDefaultAsync();

            return hotelId is > 0 ? hotelId : null;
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

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var rooms = await _context.Room
                .Include(r => r.RoomType)
                .Include(r => r.RoomStatus)
                .Where(r => r.hotel_id == hid)
                .OrderBy(r => r.room_number)
                .ToListAsync();

            var reservations = _context.Reservation.Where(r => r.Room!.hotel_id == hid);
            var payments = _context.Payment.Where(p =>
                p.Reservation!.Room!.hotel_id == hid && p.payment_status_id == PaymentStatusIds.Paid);

            // Check-in modal: today's reservations not yet checked in
            var todaysReservations = await reservations
                .Include(r => r.Guest)
                .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
                .Include(r => r.Room).ThenInclude(rm => rm!.RoomStatus)
                .Where(r => r.check_in_date >= today && r.check_in_date < tomorrow
                         && r.reservation_status_id == ReservationStatusIds.Confirmed)
                .OrderBy(r => r.Guest!.last_name)
                .ToListAsync();

            // Check-out modal: guests currently checked in
            var stays = await reservations
                .Where(r => r.reservation_status_id == ReservationStatusIds.CheckedIn)
                .ToListAsync();

            var stayIds = stays.Select(s => s.reservation_id).ToList();
            var guestIds = stays.Select(s => s.guest_id).ToList();

            var guests = await _context.Guest
                .Where(g => guestIds.Contains(g.Guest_Id))
                .ToListAsync();

            var paid = await payments
                .Where(p => stayIds.Contains(p.Reservation!.reservation_id))
                .Select(p => new { p.Reservation!.reservation_id, p.amount })
                .ToListAsync();

            var model = new HotelManagerDashboardViewModel
            {
                Rooms = rooms,
                CheckIn = new CheckInViewModel
                {
                    TodaysReservations = todaysReservations
                },
                CheckOut = new CheckOutViewModel
                {
                    Stays = stays,
                    RoomNumbers = rooms.ToDictionary(r => r.room_id, r => $"{r.room_number}"),
                    GuestNames = guests.ToDictionary(g => g.Guest_Id, g => $"{g.first_name} {g.last_name}"),
                    Balances = stays.ToDictionary(
                        s => s.reservation_id,
                        s => s.total_cost - paid.Where(p => p.reservation_id == s.reservation_id).Sum(p => p.amount))
                },
                ArrivalsToday = await reservations.CountAsync(r =>
                    r.check_in_date >= today && r.check_in_date < tomorrow
                    && r.reservation_status_id != ReservationStatusIds.Cancelled),
                DeparturesToday = await reservations.CountAsync(r =>
                    r.check_out_date >= today && r.check_out_date < tomorrow
                    && r.reservation_status_id != ReservationStatusIds.Cancelled),
                CheckInsToday = await reservations.CountAsync(r =>
                    r.actual_check_in >= today && r.actual_check_in < tomorrow),
                CheckOutsToday = await reservations.CountAsync(r =>
                    r.actual_check_out >= today && r.actual_check_out < tomorrow)
            };

            // Revenue for this week (Monday to Sunday)
            int mondayOffset = ((int)today.DayOfWeek + 6) % 7;
            var weekStart = today.AddDays(-mondayOffset);
            var weekEnd = weekStart.AddDays(7);

            var weekPayments = await payments
                .Where(p => p.payment_date >= weekStart && p.payment_date < weekEnd)
                .Select(p => new { p.payment_date, p.amount })
                .ToListAsync();

            model.WeekRevenue = Enumerable.Range(0, 7).Select(i =>
            {
                var day = weekStart.AddDays(i);
                return new DailyRevenue
                {
                    Label = day.ToString("ddd"),
                    Amount = weekPayments.Where(p => p.payment_date.Date == day).Sum(p => p.amount)
                };
            }).ToList();

            model.RevenueToday = model.WeekRevenue[mondayOffset].Amount;

            return View("HotelManagerDashboard", model);
        }

        // GET: HotelManager/StaffManagement
        [HttpGet]
        public async Task<IActionResult> StaffManagement()
        {
            if (!IsManager())
                return RedirectToAction("Login", "Account");

            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            var accounts = await _context.User
                .Include(u => u.Hotel)
                .Where(u => u.role_id == Roles.HotelStaffId && u.Hotel_id == hid)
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

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            // Everything below is limited to THIS hotel (reservations and payments go through the room)
            var reservations = _context.Reservation.Where(r => r.Room!.hotel_id == hid);
            var payments = _context.Payment.Where(p =>
                p.Reservation!.Room!.hotel_id == hid && p.payment_status_id == PaymentStatusIds.Paid);

            var hotel = await _context.Hotel.FirstOrDefaultAsync(h => h.Hotel_id == hid);
            if (hotel == null)
                return NotFound();

            var model = new HotelManagerDashboardViewModel
            {
                Hotel = hotel,

                RoomTypes = await _context.RoomType
                    .Where(t => t.hotel_id == hid)
                    .OrderBy(t => t.type_name)
                    .ToListAsync(),
                Rooms = await _context.Room
                    .Include(r => r.RoomType)
                    .Include(r => r.RoomStatus)
                    .Where(r => r.hotel_id == hid)
                    .OrderBy(r => r.room_number)
                    .ToListAsync(),
                RoomStatuses = await _context.RoomStatus.ToListAsync(),

                ArrivalsToday = await reservations.CountAsync(r =>
                    r.check_in_date >= today && r.check_in_date < tomorrow
                    && r.reservation_status_id != ReservationStatusIds.Cancelled),

                DeparturesToday = await reservations.CountAsync(r =>
                    r.check_out_date >= today && r.check_out_date < tomorrow
                    && r.reservation_status_id != ReservationStatusIds.Cancelled),

                CheckInsToday = await reservations.CountAsync(r =>
                    r.actual_check_in >= today && r.actual_check_in < tomorrow),

                CheckOutsToday = await reservations.CountAsync(r =>
                    r.actual_check_out >= today && r.actual_check_out < tomorrow)
            };

            // Revenue for this week (Monday to Sunday)
            int mondayOffset = ((int)today.DayOfWeek + 6) % 7;
            var weekStart = today.AddDays(-mondayOffset);
            var weekEnd = weekStart.AddDays(7);

            var weekPayments = await payments
                .Where(p => p.payment_date >= weekStart && p.payment_date < weekEnd)
                .Select(p => new { p.payment_date, p.amount })
                .ToListAsync();

            model.WeekRevenue = Enumerable.Range(0, 7).Select(i =>
            {
                var day = weekStart.AddDays(i);
                return new DailyRevenue
                {
                    Label = day.ToString("ddd"),
                    Amount = weekPayments.Where(p => p.payment_date.Date == day).Sum(p => p.amount)
                };
            }).ToList();

            model.RevenueToday = model.WeekRevenue[mondayOffset].Amount;

            ViewBag.Managers = await _context.User
            .Include(u => u.Hotel)
            .Where(u => u.role_id == Roles.HotelManagerId)
            .OrderBy(u => u.Last_name)
            .ToListAsync();

            return View(model);
        }

        // GET: HotelManager/ReservationManagement
        public async Task<IActionResult> ReservationManagement()
        {
            if (!IsManager())
                return RedirectToAction("Login", "Account");

            var hotelId = await GetHotelIdAsync();
            if (hotelId == null)
                return RedirectToAction("Login", "Account");
            var hid = hotelId.Value;

            var model = new ReservationManagementViewModel
            {
                Reservation = await _context.Reservation
                    .Include(r => r.Guest).ThenInclude(g => g!.GuestPreference)
                    .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
                    .Include(r => r.ReservationType)
                    .Include(r => r.ReservationStatus)
                    .Where(r => r.Room!.hotel_id == hid)
                    .OrderByDescending(r => r.check_in_date)
                    .ToListAsync(),

                Room = await _context.Room
                    .Include(r => r.RoomType)
                    .Where(r => r.hotel_id == hid)
                    .OrderBy(r => r.room_number)
                    .ToListAsync(),

                RoomTypes = await _context.RoomType
                    .Where(t => t.hotel_id == hid)
                    .OrderBy(t => t.type_name)
                    .ToListAsync()
            };

            return View(model);
        }
    }
}
