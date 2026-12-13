using Duyan.Data;
using Duyan.Models.ViewModels;
using Duyan.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class CheckOutController : BaseController
    {
        private readonly FrontDeskService _service;

        public CheckOutController(ApplicationDbContext context, FrontDeskService service) : base(context)
        {
            _service = service;
        }

        private async Task<int?> GetHotelIdAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");
            if (userId == null || (role != "Hotel Manager" && role != "Hotel Staff")) return null;

            return await _context.User
                .Where(u => u.User_id == userId.Value)
                .Select(u => (int?)u.Hotel_id)
                .FirstOrDefaultAsync();
        }

        // POST: CheckOut/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CheckOutViewModel model)
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");

            var error = ModelState.IsValid
                ? await _service.CheckOutAsync(hotelId.Value, model.ReservationId, model.Received, model.PaymentMethodId, model.AdditionalCharges)
                : ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;

            if (error != null) TempData["Error"] = error;
            else TempData["Success"] = $"Guest checked out successfully! Change: ₱{_service.Change:N2}";

            return HttpContext.Session.GetString("Role") == "Hotel Staff"
                ? RedirectToAction("Hotel_Staff", "HotelStaff")
                : RedirectToAction("Dashboard", "HotelManager");
        }
    }
}