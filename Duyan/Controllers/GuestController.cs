using Microsoft.AspNetCore.Mvc;
using Duyan.Data;   
using Duyan.Models;

namespace Duyan.Controllers
{
    public class GuestController : BaseController
    {

        public GuestController(ApplicationDbContext context) : base(context) {}
        //adding _GuestService to handle guest-related operations


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Guest input)
        {
            if (!TryGetHotelId(out int hotelId))
                return RedirectToAction("Login", "Account"); // your login action

            var guest = _context.Guest.FirstOrDefault(
                g => g.Guest_Id == input.Guest_Id && g.hotel_id == hotelId);

            if (guest == null || !ModelState.IsValid)
            {
                TempData["Error"] = "Unable to update guest.";
                return BackToGuests();
            }

            guest.first_name = input.first_name;
            guest.last_name = input.last_name;
            guest.email = input.email;
            guest.contact_number = input.contact_number;
            guest.address = input.address;
            _context.SaveChanges();

            TempData["Success"] = "Guest updated.";
            return BackToGuests();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            if (!TryGetHotelId(out int hotelId))
                return RedirectToAction("Login", "Account");

            var guest = _context.Guest.FirstOrDefault(
                g => g.Guest_Id == id && g.hotel_id == hotelId);

            if (guest == null)
            {
                TempData["Error"] = "Guest not found.";
                return BackToGuests();
            }

            // Match this to your Reservation model's guest property
            if (_context.Reservation.Any(r => r.guest_id == id))
            {
                TempData["Error"] = "Guests with reservations can't be deleted.";
                return BackToGuests();
            }

            var preferences = _context.GuestPreference.Where(p => p.guest_id == id);
            _context.GuestPreference.RemoveRange(preferences);
            _context.Guest.Remove(guest);
            _context.SaveChanges();

            TempData["Success"] = "Guest deleted.";
            return BackToGuests();
        }

        private bool TryGetHotelId(out int hotelId) //transfer in service
        {
            var role = HttpContext.Session.GetString("Role");
            bool parsed = int.TryParse(HttpContext.Session.GetString("HotelId"), out hotelId);

            return parsed && hotelId > 0 &&
                   (role == "Hotel Manager" || role == "Hotel Staff");
        }

        private IActionResult BackToGuests() // Guest List will still be created
        {
            return RedirectToAction("Guests", "HotelManager");
        }
    }
}