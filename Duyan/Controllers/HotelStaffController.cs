using Microsoft.AspNetCore.Mvc;

namespace Duyan.Controllers
{
    public class HotelStaffController : Controller
    {
        // GET: HotelStaff/Hotel_Staff
        public IActionResult Hotel_Staff()
        {
            return View("HotelStaffDashboard");
        }
    }
}