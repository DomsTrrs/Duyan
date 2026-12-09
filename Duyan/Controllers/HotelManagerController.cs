using Microsoft.AspNetCore.Mvc;

namespace Duyan.Controllers
{
    public class HotelManagerController : Controller
    {
        // Must match the role text your login saves in the session for hotel managers
        private const string ManagerRole = "Hotel Manager";

        private bool IsManager()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");
            return userId != null && role == ManagerRole;
        }

        // GET: HotelManager/Dashboard
        public IActionResult Dashboard()
        {
            if (!IsManager())
                return RedirectToAction("Login", "Account");

            return View("HotelManagerDashboard");
        }
    }
}