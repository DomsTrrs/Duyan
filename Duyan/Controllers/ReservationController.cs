using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Duyan.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class ReservationController : BaseController
    {
        private readonly BookingService _bookingService;

        public ReservationController(ApplicationDbContext context, BookingService bookingService)
            : base(context)
        {
            _bookingService = bookingService;
        }

        // POST: Reservation/Create (public, from the login page)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReservationRequestViewModel model)
        {
            IActionResult Fail(string message)
            {
                TempData["BookingError"] = message;
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid) return Fail("Please complete all fields.");

            var checkIn = model.CheckIn!.Value.Date;
            var checkOut = model.CheckOut!.Value.Date;
            if (checkIn < DateTime.Today || checkOut <= checkIn) return Fail("Invalid dates.");

            var room = await _bookingService.FindAvailableRoomAsync(
                model.HotelId, model.RoomTypeId, checkIn, checkOut);
            if (room == null) return Fail("No room of that type is available for those dates.");

            var email = model.Email.Trim();
            var firstName = model.FirstName.Trim();
            var lastName = model.LastName.Trim();
            var contact = model.ContactNumber.Trim();
            var address = model.Address.Trim();

            var guest = await _context.Guest.FirstOrDefaultAsync(g =>
                g.hotel_id == model.HotelId && g.email == email
                && g.first_name == firstName && g.last_name == lastName
                && g.contact_number == contact && g.address == address);

            if (guest == null)
            {
                guest = new Guest
                {
                    hotel_id = model.HotelId,
                    first_name = model.FirstName.Trim(),
                    last_name = model.LastName.Trim(),
                    email = email,
                    contact_number = model.ContactNumber.Trim(),
                    address = model.Address.Trim(),
                    created_at = DateTime.Now
                };
                _context.Guest.Add(guest);
                await _context.SaveChangesAsync();
            }

            _context.Reservation.Add(new Reservation
            {
                guest_id = guest.Guest_Id,
                room_id = room.room_id,
                check_in_date = checkIn,
                check_out_date = checkOut,
                number_of_guests = room.RoomType!.max_occupancy,
                total_cost = room.RoomType.base_rate * (checkOut - checkIn).Days,
                reservation_type_id = ReservationTypeIds.Online,
                reservation_status_id = ReservationStatusIds.Confirmed
            });
            await _context.SaveChangesAsync();

            TempData["BookingMessage"] = "Reservation placed!";
            return RedirectToAction("Login", "Account");
        }

        // POST: Reservation/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ReservationEditViewModel model)
        {
            if (!TryGetHotelId(out int hotelId))
                return RedirectToAction("Login", "Account");

            var reservation = await _context.Reservation
                .Include(r => r.Guest)
                .FirstOrDefaultAsync(r => r.reservation_id == model.reservation_id
                                          && r.Guest!.hotel_id == hotelId);

            if (reservation == null || !ModelState.IsValid)
                return Fail("Unable to update the reservation.");

            if (reservation.reservation_status_id != ReservationStatusIds.Confirmed)
                return Fail("Only confirmed reservations can be edited.");

            var cancelling = model.reservation_status_id == ReservationStatusIds.Cancelled;
            if (!cancelling && model.reservation_status_id != ReservationStatusIds.Confirmed)
                return Fail("Invalid status.");

            // Room and dates only matter if the booking stays active
            if (!cancelling)
            {
                var checkIn = model.check_in_date.Date;
                var checkOut = model.check_out_date.Date;
                if (checkOut <= checkIn) return Fail("Check-out must be after check-in.");

                var room = await _context.Room
                    .Include(r => r.RoomType)
                    .FirstOrDefaultAsync(r => r.room_id == model.room_id && r.hotel_id == hotelId);
                if (room == null) return Fail("Room not found.");

                var moved = room.room_id != reservation.room_id
                    || checkIn != reservation.check_in_date.Date
                    || checkOut != reservation.check_out_date.Date;

                var taken = moved && await _context.Reservation.AnyAsync(r =>
                    r.reservation_id != reservation.reservation_id
                    && r.room_id == room.room_id
                    && r.reservation_status_id != ReservationStatusIds.Cancelled
                    && r.reservation_status_id != ReservationStatusIds.CheckedOut
                    && r.check_in_date < checkOut
                    && r.check_out_date > checkIn);
                if (taken) return Fail("That room is already booked for those dates.");

                // Recompute the price only when the room or dates changed
                if (room.room_id != reservation.room_id
                    || checkIn != reservation.check_in_date.Date
                    || checkOut != reservation.check_out_date.Date)
                {
                    reservation.total_cost = room.RoomType!.base_rate * (checkOut - checkIn).Days;
                }

                reservation.room_id = room.room_id;
                reservation.check_in_date = checkIn;
                reservation.check_out_date = checkOut;
            }
            else
            {
                reservation.reservation_status_id = ReservationStatusIds.Cancelled;
                reservation.cancelled_at = DateTime.Now;
            }

            var guest = reservation.Guest!;
            guest.first_name = model.first_name.Trim();
            guest.last_name = model.last_name.Trim();
            guest.email = model.email.Trim();
            guest.contact_number = model.contact_number.Trim();
            guest.address = model.address.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = cancelling ? "Reservation cancelled." : "Reservation updated.";
            return BackToReservations();
        }

        // POST: Reservation/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int reservation_id)
        {
            if (!TryGetHotelId(out int hotelId))
                return RedirectToAction("Login", "Account");

            var reservation = await _context.Reservation
                .Include(r => r.Payments)
                .FirstOrDefaultAsync(r => r.reservation_id == reservation_id
                                          && r.Guest!.hotel_id == hotelId);

            if (reservation == null) return Fail("Reservation not found.");
            if (reservation.reservation_status_id == ReservationStatusIds.CheckedIn)
                return Fail("Check the guest out before deleting.");
            if (reservation.Payments.Any())
                return Fail("Reservations with payments can't be deleted.");

            _context.Reservation.Remove(reservation);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Reservation deleted.";
            return BackToReservations();
        }

        private bool TryGetHotelId(out int hotelId)
        {
            var role = HttpContext.Session.GetString("Role");
            bool parsed = int.TryParse(HttpContext.Session.GetString("HotelId"), out hotelId);

            return parsed && hotelId > 0 &&
                   (role == "Hotel Manager" || role == "Hotel Staff");
        }

        private IActionResult Fail(string message)
        {
            TempData["Error"] = message;
            return BackToReservations();
        }

        private IActionResult BackToReservations()
        {
            return RedirectToAction("ReservationManagement", "HotelManager");
        }
    }
}