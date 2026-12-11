
using Duyan.Data;
using Duyan.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class ReservationController : BaseController
    {
        private const string HotelManagerRole = "Hotel Manager";
        private const string HotelStaffRole = "Hotel Staff";

        public ReservationController(ApplicationDbContext context)
            : base(context) { }

        private string? CurrentRole =>
            HttpContext.Session.GetString("Role");

        private int CurrentUserId =>
            HttpContext.Session.GetInt32("UserId") ?? -1;

        private int CurrentHotelId =>
            int.TryParse(HttpContext.Session.GetString("HotelId"), out var id)
                ? id : -1;

        private bool IsManager => CurrentRole == HotelManagerRole;
        private bool IsStaff => CurrentRole == HotelStaffRole;

        // Only Hotel Managers and Hotel Staff can manage reservations.
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if ((!IsManager && !IsStaff) || CurrentHotelId <= 0)
            {
                context.Result = StatusCode(StatusCodes.Status403Forbidden);
                return;
            }

            base.OnActionExecuting(context);
        }

        // Checks whether a room belongs to the current hotel.
        // Also loads its RoomType to access the base_rate.
        private async Task<Room?> GetHotelRoomAsync(int roomId)
        {
            return await _context.Room
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r =>
                    r.room_id == roomId &&
                    r.hotel_id == CurrentHotelId);
        }

        // Loads guest and room dropdowns.
        private async Task LoadDropdownsAsync(
            int? guestId = null,
            int? roomId = null)
        {
            var guests = await _context.Guest
                .Where(g => g.hotel_id == CurrentHotelId)
                .OrderBy(g => g.last_name)
                .ToListAsync();

            var rooms = await _context.Room
                .Where(r => r.hotel_id == CurrentHotelId)
                .OrderBy(r => r.room_number)
                .ToListAsync();

            ViewBag.Guests = new SelectList(
                guests,
                "Guest_Id",
                "email",
                guestId);

            ViewBag.Rooms = new SelectList(
                rooms,
                "room_id",
                "room_number",
                roomId);
        }

        // Checks overlapping reservations for a room.
        private async Task<bool> IsRoomAvailableAsync(
            int roomId,
            DateTime checkIn,
            DateTime checkOut,
            int excludeReservationId = 0)
        {
            return !await _context.Reservation.AnyAsync(r =>
                r.room_id == roomId &&
                r.reservation_id != excludeReservationId &&
                (r.status == ReservationStatus.Confirmed ||
                 r.status == ReservationStatus.CheckedIn) &&
                r.check_in_date < checkOut &&
                r.check_out_date > checkIn);
        }

        // GET: Reservation/Index
        public async Task<IActionResult> Index()
        {
            var reservations = await _context.Reservation
                .Include(r => r.Room)
                .Where(r => _context.Room.Any(room =>
                    room.room_id == r.room_id &&
                    room.hotel_id == CurrentHotelId))
                .OrderByDescending(r => r.created_at)
                .ToListAsync();

            return View(reservations);
        }

        // GET: Reservation/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var reservation = await _context.Reservation
                .Include(r => r.Room)
                .FirstOrDefaultAsync(r =>
                    r.reservation_id == id &&
                    _context.Room.Any(room =>
                        room.room_id == r.room_id &&
                        room.hotel_id == CurrentHotelId));

            if (reservation == null)
                return NotFound();

            var guest = await _context.Guest.FirstOrDefaultAsync(g =>
                g.Guest_Id == reservation.guest_id &&
                g.hotel_id == CurrentHotelId);

            if (guest == null)
                return NotFound();

            ViewBag.Guest = guest;

            return View(reservation);
        }

        // GET: Reservation/Create
        public async Task<IActionResult> Create()
        {
            await LoadDropdownsAsync();

            return View();
        }

        // POST: Reservation/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Reservation reservation)
        {
            ModelState.Remove(nameof(reservation.Room));
            ModelState.Remove(nameof(reservation.Payments));
            ModelState.Remove(nameof(reservation.created_at));
            ModelState.Remove(nameof(reservation.status));
            ModelState.Remove(nameof(reservation.total_cost));
            ModelState.Remove(nameof(reservation.actual_check_in));
            ModelState.Remove(nameof(reservation.actual_check_out));
            ModelState.Remove(nameof(reservation.cancelled_at));

            await LoadDropdownsAsync(
                reservation.guest_id,
                reservation.room_id);

            if (!ModelState.IsValid)
                return View(reservation);

            // Validate guest ownership.
            bool guestExists = await _context.Guest.AnyAsync(g =>
                g.Guest_Id == reservation.guest_id &&
                g.hotel_id == CurrentHotelId);

            if (!guestExists)
            {
                ModelState.AddModelError("guest_id",
                    "Please select a valid guest.");

                return View(reservation);
            }

            // Validate room ownership.
            var room = await GetHotelRoomAsync(reservation.room_id);

            if (room == null)
            {
                ModelState.AddModelError("room_id",
                    "Please select a valid room.");

                return View(reservation);
            }

            // Validate room type.
            if (room.RoomType == null ||
                room.RoomType.hotel_id != CurrentHotelId)
            {
                ModelState.AddModelError("room_id",
                    "The selected room has no valid room type.");

                return View(reservation);
            }

            // Validate reservation dates.
            if (reservation.check_in_date.Date < DateTime.Today ||
                reservation.check_out_date.Date <= reservation.check_in_date.Date)
            {
                ModelState.AddModelError("check_out_date",
                    "Please enter valid check-in and check-out dates.");

                return View(reservation);
            }

            // Check overlapping reservations.
            bool available = await IsRoomAvailableAsync(
                reservation.room_id,
                reservation.check_in_date,
                reservation.check_out_date);

            if (!available)
            {
                ModelState.AddModelError("room_id",
                    "This room is already reserved during the selected dates.");

                return View(reservation);
            }

            // Calculate the reservation cost using RoomType base_rate.
            int numberOfDays =
                (reservation.check_out_date.Date -
                 reservation.check_in_date.Date).Days;

            reservation.total_cost =
                room.RoomType.base_rate * numberOfDays;

            // Set server-controlled values.
            reservation.status = ReservationStatus.Confirmed;
            reservation.created_at = DateTime.Now;
            reservation.actual_check_in = null;
            reservation.actual_check_out = null;
            reservation.cancelled_at = null;
            reservation.Room = null;

            _context.Reservation.Add(reservation);
            await _context.SaveChangesAsync();

            LogActivity(
                $"Created reservation #{reservation.reservation_id}");

            TempData["Success"] =
                "Reservation created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Reservation/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var reservation = await _context.Reservation
                .FirstOrDefaultAsync(r =>
                    r.reservation_id == id &&
                    _context.Room.Any(room =>
                        room.room_id == r.room_id &&
                        room.hotel_id == CurrentHotelId));

            if (reservation == null)
                return NotFound();

            if (reservation.status != ReservationStatus.Confirmed)
            {
                TempData["Error"] =
                    "Only confirmed reservations can be edited.";

                return RedirectToAction(nameof(Index));
            }

            await LoadDropdownsAsync(
                reservation.guest_id,
                reservation.room_id);

            return View(reservation);
        }

        // POST: Reservation/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Reservation reservation)
        {
            var dbReservation = await _context.Reservation
                .FirstOrDefaultAsync(r =>
                    r.reservation_id == id &&
                    _context.Room.Any(room =>
                        room.room_id == r.room_id &&
                        room.hotel_id == CurrentHotelId));

            if (dbReservation == null)
                return NotFound();

            if (dbReservation.status != ReservationStatus.Confirmed)
                return BadRequest("Only confirmed reservations can be edited.");

            ModelState.Remove(nameof(reservation.Room));
            ModelState.Remove(nameof(reservation.Payments));
            ModelState.Remove(nameof(reservation.created_at));
            ModelState.Remove(nameof(reservation.status));
            ModelState.Remove(nameof(reservation.total_cost));
            ModelState.Remove(nameof(reservation.actual_check_in));
            ModelState.Remove(nameof(reservation.actual_check_out));
            ModelState.Remove(nameof(reservation.cancelled_at));

            await LoadDropdownsAsync(
                reservation.guest_id,
                reservation.room_id);

            if (!ModelState.IsValid)
                return View(reservation);

            // Validate guest ownership.
            bool guestExists = await _context.Guest.AnyAsync(g =>
                g.Guest_Id == reservation.guest_id &&
                g.hotel_id == CurrentHotelId);

            if (!guestExists)
            {
                ModelState.AddModelError("guest_id",
                    "Please select a valid guest.");

                return View(reservation);
            }

            // Validate room ownership.
            var room = await GetHotelRoomAsync(reservation.room_id);

            if (room == null)
            {
                ModelState.AddModelError("room_id",
                    "Please select a valid room.");

                return View(reservation);
            }

            // Validate room type.
            if (room.RoomType == null ||
                room.RoomType.hotel_id != CurrentHotelId)
            {
                ModelState.AddModelError("room_id",
                    "The selected room has no valid room type.");

                return View(reservation);
            }

            // Validate reservation dates.
            if (reservation.check_in_date.Date < DateTime.Today ||
                reservation.check_out_date.Date <= reservation.check_in_date.Date)
            {
                ModelState.AddModelError("check_out_date",
                    "Please enter valid reservation dates.");

                return View(reservation);
            }

            // Check overlapping reservations.
            bool available = await IsRoomAvailableAsync(
                reservation.room_id,
                reservation.check_in_date,
                reservation.check_out_date,
                id);

            if (!available)
            {
                ModelState.AddModelError("room_id",
                    "This room is already reserved during the selected dates.");

                return View(reservation);
            }

            int numberOfDays =
                (reservation.check_out_date.Date -
                 reservation.check_in_date.Date).Days;

            // Update only the editable fields.
            dbReservation.guest_id = reservation.guest_id;
            dbReservation.room_id = reservation.room_id;
            dbReservation.check_in_date = reservation.check_in_date;
            dbReservation.check_out_date = reservation.check_out_date;
            dbReservation.number_of_guests = reservation.number_of_guests;

            // Calculate total cost using RoomType base_rate.
            dbReservation.total_cost =
                room.RoomType.base_rate * numberOfDays;

            await _context.SaveChangesAsync();

            LogActivity(
                $"Updated reservation #{dbReservation.reservation_id}");

            TempData["Success"] =
                "Reservation updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Reservation/CheckIn/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(int id)
        {
            var reservation = await _context.Reservation
                .FirstOrDefaultAsync(r =>
                    r.reservation_id == id &&
                    _context.Room.Any(room =>
                        room.room_id == r.room_id &&
                        room.hotel_id == CurrentHotelId));

            if (reservation == null)
                return NotFound();

            if (reservation.status != ReservationStatus.Confirmed)
            {
                TempData["Error"] =
                    "Only confirmed reservations can be checked in.";

                return RedirectToAction(nameof(Index));
            }

            if (DateTime.Today < reservation.check_in_date.Date ||
                DateTime.Today >= reservation.check_out_date.Date)
            {
                TempData["Error"] =
                    "Check-in is not allowed outside the reservation dates.";

                return RedirectToAction(nameof(Index));
            }

            reservation.status = ReservationStatus.CheckedIn;
            reservation.actual_check_in = DateTime.Now;

            await _context.SaveChangesAsync();

            LogActivity(
                $"Checked in reservation #{reservation.reservation_id}");

            TempData["Success"] = "Guest checked in successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Reservation/CheckOut/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckOut(int id)
        {
            var reservation = await _context.Reservation
                .FirstOrDefaultAsync(r =>
                    r.reservation_id == id &&
                    _context.Room.Any(room =>
                        room.room_id == r.room_id &&
                        room.hotel_id == CurrentHotelId));

            if (reservation == null)
                return NotFound();

            if (reservation.status != ReservationStatus.CheckedIn)
            {
                TempData["Error"] =
                    "Only checked-in reservations can be checked out.";

                return RedirectToAction(nameof(Index));
            }

            reservation.status = ReservationStatus.CheckedOut;
            reservation.actual_check_out = DateTime.Now;

            await _context.SaveChangesAsync();

            LogActivity(
                $"Checked out reservation #{reservation.reservation_id}");

            TempData["Success"] = "Guest checked out successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Reservation/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var reservation = await _context.Reservation
                .FirstOrDefaultAsync(r =>
                    r.reservation_id == id &&
                    _context.Room.Any(room =>
                        room.room_id == r.room_id &&
                        room.hotel_id == CurrentHotelId));

            if (reservation == null)
                return NotFound();

            if (reservation.status != ReservationStatus.Confirmed)
            {
                TempData["Error"] =
                    "Only confirmed reservations can be cancelled.";

                return RedirectToAction(nameof(Index));
            }

            reservation.status = ReservationStatus.Cancelled;
            reservation.cancelled_at = DateTime.Now;

            await _context.SaveChangesAsync();

            LogActivity(
                $"Cancelled reservation #{reservation.reservation_id}");

            TempData["Success"] =
                "Reservation cancelled successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
