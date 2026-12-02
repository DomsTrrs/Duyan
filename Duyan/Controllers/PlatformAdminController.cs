using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class PlatformAdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PlatformAdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Same check you already use, shared by every Platform Admin page

        public async Task<IActionResult> Dashboard()
        {

            var vm = new PlatformDashboardViewModel
            {
                RegisteredHotels = await _context.Hotel.Where(h => h.Hotel_id != -1).CountAsync(),
                
                ActiveHotels = await _context.Hotel.Where(h => h.Hotel_id != -1).CountAsync(h => h.Status == HotelStatus.Active),
                
                SuspendedOrDeactivated = await _context.Hotel.CountAsync(h =>h.Status == HotelStatus.Suspended || 
                h.Status == HotelStatus.Deactivated),
                
                HotelAdministrators = await _context.User.CountAsync(u => u.role == "Hotel Manager"),
                
                HotelStaff = await _context.User.CountAsync(u => u.role == "Hotel Staff"),
                
                Accounts = await _context.User
                    .Include(u => u.Hotel)
                    .Where(u => u.role == "Hotel Manager" || u.role == "Hotel Staff")
                    .OrderBy(u => u.role)
                    .ThenBy(u => u.Last_name)
                    .ToListAsync(),

                LatestHotels = await _context.Hotel
                    .Include(h => h.User)
                    .Where(h => h.Hotel_id != -1)
                    .OrderByDescending(h => h.created_at)
                    .Take(5)
                    .ToListAsync()
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> HotelManagement()
        {
            var vm = new PlatformDashboardViewModel
            {
                RegisteredHotels = await _context.Hotel.CountAsync(),
                ActiveHotels = await _context.Hotel.CountAsync(h => h.Status == HotelStatus.Active),
                SuspendedOrDeactivated = await _context.Hotel.CountAsync(h => h.Status == HotelStatus.Suspended || h.Status == HotelStatus.Deactivated),
                HotelAdministrators = await _context.User.CountAsync(u => u.role == "Hotel Manager"),
                HotelStaff = await _context.User.CountAsync(u => u.role == "Hotel Staff"),

                LatestHotels = await _context.Hotel
                .Include(h => h.User)
                .OrderByDescending(h => h.created_at)
                .Take(5)
                .ToListAsync()
                };

            var hotels = await _context.Hotel
            .Include(h => h.User)
            .OrderByDescending(h => h.created_at)
            .Where(h => h.Hotel_id != -1)
            .ToListAsync();

            return View(hotels);
        }

        [HttpGet]
        public async Task<IActionResult> Accounts()
        {
            var accounts = await _context.User
                .Include(u => u.Hotel)
                .Where(u => u.role == "Hotel Manager" || u.role == "Hotel Staff")
                .OrderBy(u => u.role)
                .ThenBy(u => u.Last_name)
                .ToListAsync();

            return View(accounts);
        }
    }
}