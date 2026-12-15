using Duyan.Data;
using Duyan.Models.ViewModels;
using Duyan.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class CheckInController : BaseController
    {
        private readonly FrontDeskService _service;

        public CheckInController(ApplicationDbContext context, FrontDeskService service) : base(context)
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

        // POST: CheckIn/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CheckInViewModel model)
        {
            var hotelId = await GetHotelIdAsync();
            if (hotelId == null) return RedirectToAction("Login", "Account");

            var error = ModelState.IsValid
                ? await _service.CheckInAsync(hotelId.Value, model)
                : ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;

            if (error != null) TempData["Error"] = error;
            else TempData["Success"] = "Guest checked in successfully!";

            return HttpContext.Session.GetString("Role") == "Hotel Staff"
                ? RedirectToAction("Hotel_Staff", "HotelStaff")
                : RedirectToAction("Dashboard", "HotelManager");
        }
    }
}