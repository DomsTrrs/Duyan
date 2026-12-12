using System.Data;
using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class ReservationController : BaseController
    {
        public ReservationController(ApplicationDbContext context) : base(context) { }

        public IActionResult Index()
        {
            return View();
        }

        // GET: Reservation/RoomOptions?hotelId=1 (fills the two dropdowns)
        [HttpGet]
        public async Task<IActionResult> RoomOptions(int hotelId)
        {
            var rooms = await _context.Room
                .Where(r => r.hotel_id == hotelId && r.status != "Under Maintenance")
                .Select(r => new
                {
                    roomId = r.room_id,
                    roomNumber = r.room_number,
                    rate = r.RoomType.base_rate,
                    typeId = r.room_type_id,
                    typeName = r.RoomType.type_name,
                    capacity = r.RoomType.max_occupancy
                })
                .ToListAsync();

            return Json(rooms);
        }

        // POST: Reservation/Create (public, from the login page)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReservationRequestViewModel model)
        {
            IActionResult Fail(string message)
            {
                TempData["Error"] = message;
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid) return Fail("Please complete all fields.");

            var checkIn = model.CheckIn!.Value.Date;
            var checkOut = model.CheckOut!.Value.Date;
            if (checkIn < DateTime.Today || checkOut <= checkIn) return Fail("Invalid dates.");

            bool hotelOk = await _context.Hotel.AnyAsync(h =>
                h.Hotel_id == model.HotelId && h.Hotel_id != -1 && h.Status == "Active");
            if (!hotelOk) return Fail("Hotel is not available.");

            using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var room = await _context.Room
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.room_id == model.RoomId
                                       && r.hotel_id == model.HotelId
                                       && r.status != "Under Maintenance");
            if (room == null) return Fail("Room is not available.");

            bool taken = await _context.Reservation.AnyAsync(x =>
                x.room_id == room.room_id
                && x.status != ReservationStatus.Cancelled
                && x.check_in_date < checkOut
                && x.check_out_date > checkIn);
            if (taken) return Fail("That room is already booked for those dates.");

            var email = model.Email.Trim();
            var guest = await _context.Guest.FirstOrDefaultAsync(g =>
                g.hotel_id == model.HotelId && g.email == email);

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
                number_of_guests = room.RoomType.max_occupancy,
                total_cost = room.RoomType.base_rate * (checkOut - checkIn).Days,
                status = ReservationStatus.Confirmed
            });
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["BookingSuccess"] = true;
            return RedirectToAction("Login", "Account");
        }
    }
}