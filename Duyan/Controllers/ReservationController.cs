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
            if (!ModelState.IsValid)
            {
                TempData["BookingError"] = "Please complete all fields.";
                return RedirectToAction("Login", "Account");
            }

            var checkIn = model.CheckIn!.Value.Date;
            var checkOut = model.CheckOut!.Value.Date;
            if (checkIn < DateTime.Today || checkOut <= checkIn)
            {
                TempData["BookingError"] = "Invalid dates.";
                return RedirectToAction("Login", "Account");
            }

            var room = await _bookingService.FindAvailableRoomAsync(
                model.HotelId, model.RoomTypeId, checkIn, checkOut);
            if (room == null)
            {
                TempData["BookingError"] = "No room of that type is available for those dates.";
                return RedirectToAction("Login", "Account");
            }

            var email = model.Email.Trim();
            var firstName = model.FirstName.Trim();
            var lastName = model.LastName.Trim();
            var contact = model.ContactNumber.Trim();
            var guest = await _context.Guest.Include(g => g.GuestPreference).FirstOrDefaultAsync(g =>
                g.hotel_id == model.HotelId && g.email == email
                && g.first_name == firstName && g.last_name == lastName
                && g.contact_number == contact);

            guest ??= new Guest
            {
                hotel_id = model.HotelId,
                first_name = firstName,
                last_name = lastName,
                email = email,
                contact_number = contact,
                address = string.Empty,
                created_at = DateTime.Now
            };

            SetPreferences(guest, model);

            _context.Reservation.Add(new Reservation
            {
                Guest = guest,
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

        // POST: Reservation/CreateWalkIn (from Reservation Management)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateWalkIn(ReservationRequestViewModel model)
        {
            var role = HttpContext.Session.GetString("Role");
            if (!int.TryParse(HttpContext.Session.GetString("HotelId"), out int hotelId)
                || (role != "Hotel Manager" && role != "Hotel Staff"))
                return RedirectToAction("Login", "Account");

            var page = role == "Hotel Staff" ? "HotelStaff" : "HotelManager";

            // The hotel comes from the session, not the form
            model.HotelId = hotelId;
            ModelState.Remove(nameof(model.HotelId));
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please complete all fields.";
                return RedirectToAction("ReservationManagement", page);
            }

            var checkIn = model.CheckIn!.Value.Date;
            var checkOut = model.CheckOut!.Value.Date;
            if (checkIn < DateTime.Today || checkOut <= checkIn)
            {
                TempData["Error"] = "Invalid dates.";
                return RedirectToAction("ReservationManagement", page);
            }

            var room = await _bookingService.FindAvailableRoomAsync(
                hotelId, model.RoomTypeId, checkIn, checkOut);
            if (room == null)
            {
                TempData["Error"] = "No room of that type is available for those dates.";
                return RedirectToAction("ReservationManagement", page);
            }

            var email = model.Email.Trim();
            var firstName = model.FirstName.Trim();
            var lastName = model.LastName.Trim();
            var contact = model.ContactNumber.Trim();
            var guest = await _context.Guest.Include(g => g.GuestPreference).FirstOrDefaultAsync(g =>
                g.hotel_id == hotelId && g.email == email
                && g.first_name == firstName && g.last_name == lastName
                && g.contact_number == contact);

            guest ??= new Guest
            {
                hotel_id = hotelId,
                first_name = firstName,
                last_name = lastName,
                email = email,
                contact_number = contact,
                address = string.Empty,
                created_at = DateTime.Now
            };

            SetPreferences(guest, model);

            _context.Reservation.Add(new Reservation
            {
                Guest = guest,
                room_id = room.room_id,
                check_in_date = checkIn,
                check_out_date = checkOut,
                number_of_guests = room.RoomType!.max_occupancy,
                total_cost = room.RoomType.base_rate * (checkOut - checkIn).Days,
                reservation_type_id = ReservationTypeIds.WalkIn,
                reservation_status_id = ReservationStatusIds.Confirmed,
                created_at = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Walk-in reservation added. Room {room.room_number} assigned.";
            return RedirectToAction("ReservationManagement", page);
        }

        private void SetPreferences(Guest guest, ReservationRequestViewModel model)
        {
            if (guest.GuestPreference == null)
            {
                guest.GuestPreference = new GuestPreference
                {
                    preference = model.Preferences?.Trim() ?? string.Empty,
                    special_requests = model.SpecialRequests?.Trim() ?? string.Empty,
                    created_at = DateTime.Now
                };
            }
            else
            {
                guest.GuestPreference.preference = model.Preferences?.Trim() ?? string.Empty;
                guest.GuestPreference.special_requests = model.SpecialRequests?.Trim() ?? string.Empty;
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateGuestPreferences(GuestPreferenceEditViewModel model)
        {
            var role = HttpContext.Session.GetString("Role");
            if (!int.TryParse(HttpContext.Session.GetString("HotelId"), out var hotelId)
                || (role != Roles.HotelManager && role != Roles.HotelStaff))
                return RedirectToAction("Login", "Account");

            var page = role == Roles.HotelStaff ? "HotelStaff" : "HotelManager";
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Preferences or special requests exceed the allowed length.";
                return RedirectToAction("ReservationManagement", page);
            }
            var canEditPreferences = await _context.Reservation.AnyAsync(r =>
                r.reservation_id == model.reservation_id
                && r.guest_id == model.guest_id
                && r.reservation_status_id == ReservationStatusIds.Confirmed
                && r.Guest!.hotel_id == hotelId);
            if (!canEditPreferences)
            {
                TempData["Error"] = "Guest preferences are only available for confirmed reservations.";
                return RedirectToAction("ReservationManagement", page);
            }
            var guest = await _context.Guest.Include(g => g.GuestPreference)
                .FirstOrDefaultAsync(g => g.Guest_Id == model.guest_id && g.hotel_id == hotelId);
            if (guest == null)
            {
                TempData["Error"] = "Guest not found.";
                return RedirectToAction("ReservationManagement", page);
            }

            guest.GuestPreference ??= new GuestPreference { guest_id = guest.Guest_Id };
            guest.GuestPreference.preference = model.preference.Trim();
            guest.GuestPreference.special_requests = model.special_requests.Trim();
            await _context.SaveChangesAsync();
            TempData["Success"] = "Guest preferences and special requests updated.";
            return RedirectToAction("ReservationManagement", page);
        }

        // POST: Reservation/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ReservationEditViewModel model)
        {
            var role = HttpContext.Session.GetString("Role");
            if (!int.TryParse(HttpContext.Session.GetString("HotelId"), out int hotelId)
                || (role != "Hotel Manager" && role != "Hotel Staff"))
                return RedirectToAction("Login", "Account");

            var page = role == "Hotel Staff" ? "HotelStaff" : "HotelManager";

            var reservation = await _context.Reservation
                .Include(r => r.Guest)
                .FirstOrDefaultAsync(r => r.reservation_id == model.reservation_id
                                          && r.Guest!.hotel_id == hotelId);

            if (reservation == null || !ModelState.IsValid)
            {
                TempData["Error"] = "Unable to update the reservation.";
                return RedirectToAction("ReservationManagement", page);
            }

            if (reservation.reservation_status_id != ReservationStatusIds.Confirmed)
            {
                TempData["Error"] = "Only confirmed reservations can be edited.";
                return RedirectToAction("ReservationManagement", page);
            }

            var cancelling = model.reservation_status_id == ReservationStatusIds.Cancelled;
            if (!cancelling && model.reservation_status_id != ReservationStatusIds.Confirmed)
            {
                TempData["Error"] = "Invalid status.";
                return RedirectToAction("ReservationManagement", page);
            }

            if (cancelling)
            {
                reservation.reservation_status_id = ReservationStatusIds.Cancelled;
                reservation.cancelled_at = DateTime.Now;
            }
            else
            {
                var checkIn = model.check_in_date.Date;
                var checkOut = model.check_out_date.Date;
                if (checkOut <= checkIn)
                {
                    TempData["Error"] = "Check-out must be after check-in.";
                    return RedirectToAction("ReservationManagement", page);
                }

                var room = await _context.Room
                    .Include(r => r.RoomType)
                    .FirstOrDefaultAsync(r => r.room_id == model.room_id && r.hotel_id == hotelId);
                if (room == null)
                {
                    TempData["Error"] = "Room not found.";
                    return RedirectToAction("ReservationManagement", page);
                }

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
                if (taken)
                {
                    TempData["Error"] = "That room is already booked for those dates.";
                    return RedirectToAction("ReservationManagement", page);
                }

                // Recompute the price only when the room or dates changed
                if (moved)
                    reservation.total_cost = room.RoomType!.base_rate * (checkOut - checkIn).Days;

                reservation.room_id = room.room_id;
                reservation.check_in_date = checkIn;
                reservation.check_out_date = checkOut;
            }

            var guest = reservation.Guest!;
            guest.first_name = model.first_name.Trim();
            guest.last_name = model.last_name.Trim();
            guest.email = model.email.Trim();
            guest.contact_number = model.contact_number.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = cancelling ? "Reservation cancelled." : "Reservation updated.";
            return RedirectToAction("ReservationManagement", page);
        }

        // POST: Reservation/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int reservation_id)
        {
            var role = HttpContext.Session.GetString("Role");
            if (!int.TryParse(HttpContext.Session.GetString("HotelId"), out int hotelId)
                || (role != "Hotel Manager" && role != "Hotel Staff"))
                return RedirectToAction("Login", "Account");

            var page = role == "Hotel Staff" ? "HotelStaff" : "HotelManager";

            var reservation = await _context.Reservation
                .Include(r => r.Payments)
                .FirstOrDefaultAsync(r => r.reservation_id == reservation_id
                                          && r.Guest!.hotel_id == hotelId);

            if (reservation == null)
            {
                TempData["Error"] = "Reservation not found.";
                return RedirectToAction("ReservationManagement", page);
            }

            if (reservation.reservation_status_id == ReservationStatusIds.CheckedIn)
            {
                TempData["Error"] = "Check the guest out before deleting.";
                return RedirectToAction("ReservationManagement", page);
            }

            if (reservation.Payments.Any())
            {
                TempData["Error"] = "Reservations with payments can't be deleted.";
                return RedirectToAction("ReservationManagement", page);
            }

            _context.Reservation.Remove(reservation);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Reservation deleted.";
            return RedirectToAction("ReservationManagement", page);
        }
    }
}
