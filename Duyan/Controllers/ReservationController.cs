/*using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class ReservationController : BaseController
    {
        public ReservationController(ApplicationDbContext context) : base(context) { }
        
        
        // GET: ReservationController
        public ActionResult Index()
        {
            return View();
        }

        // GET: ReservationController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: ReservationController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(ReservationRequestViewModel model)
        {
            IActionResult Fail(string message)
            {
                TempData["Error"] = message;
                return RedirectToAction("Login", "Account"); // your login page
            }

            if (!ModelState.IsValid) return Fail("Please complete all fields.");

            var checkIn = model.CheckIn!.Value.Date;
            var checkOut = model.CheckOut!.Value.Date;
            if (checkIn < DateTime.Today || checkOut <= checkIn) return Fail("Invalid dates.");

            bool hotelOk = await _context.Hotels.AnyAsync(h =>
                h.Hotel_id == model.HotelId && h.Hotel_id != -1 && h.Status == "Active");
            if (!hotelOk) return Fail("Hotel is not available.");

            // prevents two people from booking the same room at once
            using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var room = await _context.Rooms
                .Where(r => r.hotel_id == model.HotelId
                         && r.status != "Under Maintenance"
                         && r.RoomType.max_occupancy >= model.Guests
                         && !_context.Reservations.Any(x =>
                                x.room_id == r.Room_Id
                                && x.status != "Cancelled"
                                && x.check_in_date < checkOut
                                && x.check_out_date > checkIn))
                .OrderBy(r => r.rate)
                .FirstOrDefaultAsync();

            if (room == null) return Fail("No room is available for those dates.");

            var email = model.Email.Trim();
            var guest = await _context.Guests.FirstOrDefaultAsync(g =>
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
                _context.Guests.Add(guest);
                await _context.SaveChangesAsync(); // generates Guest_Id
            }

            int nights = (checkOut - checkIn).Days;

            _context.Reservations.Add(new Reservation
            {
                guest_id = guest.Guest_Id,
                room_id = room.Room_Id,
                check_in_date = checkIn,
                check_out_date = checkOut,
                guest_count = model.Guests,
                agreed_rate = room.rate,
                total_cost = room.rate * nights,
                status = "Pending"
            });
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["BookingSuccess"] = true;
            return RedirectToAction("Login", "Account");
        }

        // GET: ReservationController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: ReservationController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: ReservationController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: ReservationController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }
    }
}
*/