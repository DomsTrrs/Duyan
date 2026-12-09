using System.ComponentModel.DataAnnotations;

namespace Duyan.Models.ViewModels
{
    public class ReservationRequestViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Choose a hotel.")]
        public int HotelId { get; set; }

        [Required(ErrorMessage = "Enter a first name."), StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a last name."), StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter an email."), EmailAddress, StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a contact number.")]
        [RegularExpression(@"^\+?[0-9\s\-]{7,15}$", ErrorMessage = "Enter a valid contact number.")]
        public string ContactNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter an address."), StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime CheckInDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime CheckOutDate { get; set; }

        [Range(1, 20, ErrorMessage = "Guests must be at least 1.")]
        public int NumberOfGuests { get; set; } = 1;
    }

    // One row of the Hotel dropdown on the login page
    public class HotelOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal FromRate { get; set; } // lowest bookable room rate, used only for the estimate
    }
}

/* ======================================================================
   ADD TO AccountController.cs  (needs: using System.Data;
   using Microsoft.EntityFrameworkCore; using Duyan.Models; using Duyan.Models.ViewModels;)

   1) Call LoadHotels(); right before every `return View(...)` of the Login
      GET and the Login POST (including the failed-login path).

   2) Paste these members:

    private const string StatusConfirmed = "Confirmed";
    private static readonly DateTime NotYetHappened = new DateTime(1970, 1, 1); // actual_check_in/out until the real check-in/out

    private void LoadHotels()
    {
        var rates = _context.Rooms
            .Where(r => r.status != "Under Maintenance")
            .GroupBy(r => r.hotel_id)
            .Select(g => new { HotelId = g.Key, Rate = g.Min(r => r.rate) })
            .ToDictionary(x => x.HotelId, x => x.Rate);

        ViewBag.Hotels = _context.Hotels
            .Where(h => h.Status == "Active" && h.Hotel_id != -1)
            .OrderBy(h => h.Name)
            .AsEnumerable()
            .Select(h => new HotelOption
            {
                Id = h.Hotel_id,
                Name = h.Name,
                FromRate = rates.TryGetValue(h.Hotel_id, out var rate) ? rate : 0m
            })
            .ToList();
    }

    private IActionResult Fail(string message) => BadRequest(new { success = false, message });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reserve(ReservationRequestViewModel vm)
    {
        if (!ModelState.IsValid)
            return Fail(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);

        var checkIn = vm.CheckInDate.Date;
        var checkOut = vm.CheckOutDate.Date;
        if (checkIn < DateTime.Today) return Fail("Check-in can’t be in the past.");
        if (checkOut <= checkIn) return Fail("Check-out must be at least one night after check-in.");

        var hotelOk = await _context.Hotels.AnyAsync(h => h.Hotel_id == vm.HotelId && h.Status == "Active" && h.Hotel_id != -1);
        if (!hotelOk) return Fail("That hotel isn’t available. Choose another hotel.");

        // Serializable so two guests can’t be given the same room for overlapping dates
        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // Free room = not under maintenance and no overlap with a non-cancelled reservation; cheapest first
        var room = await _context.Rooms
            .Where(r => r.hotel_id == vm.HotelId
                && r.status != "Under Maintenance"
                && !_context.Reservations.Any(x => x.room_id == r.room_id
                    && x.status != "Cancelled"
                    && x.check_in_date < checkOut
                    && x.check_out_date > checkIn))
            .OrderBy(r => r.rate).ThenBy(r => r.room_id)
            .FirstOrDefaultAsync();

        if (room == null)
            return Fail("No room is free at this hotel for those dates. Try different dates.");

        var email = vm.Email.Trim();
        var guest = await _context.Guests.FirstOrDefaultAsync(g => g.hotel_id == vm.HotelId && g.email == email);
        if (guest == null)
        {
            guest = new Guest
            {
                Guest_Id = 0,
                hotel_id = vm.HotelId,
                first_name = vm.FirstName.Trim(),
                last_name = vm.LastName.Trim(),
                email = email,
                contact_number = vm.ContactNumber.Trim(),
                address = vm.Address.Trim(),
                created_at = DateTime.Now
            };
            _context.Guests.Add(guest);
            await _context.SaveChangesAsync(); // need Guest_Id for the reservation
        }

        int nights = (checkOut - checkIn).Days;
        _context.Reservations.Add(new Reservation
        {
            reservation_id = 0,
            guest_id = guest.Guest_Id,
            room_id = room.room_id,
            check_in_date = checkIn,
            check_out_date = checkOut,
            number_of_guests = vm.NumberOfGuests,
            total_cost = room.rate * nights,   // agreed rate x nights, never taken from the form
            status = StatusConfirmed,
            actual_check_in = NotYetHappened,
            actual_check_out = NotYetHappened,
            created_at = DateTime.Now
        });
        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return Json(new { success = true, message = "Reservation placed" });
    }
   ====================================================================== */