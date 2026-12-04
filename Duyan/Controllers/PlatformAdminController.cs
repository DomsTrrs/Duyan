using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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

        // Fills the Hotel dropdown of the Register Hotel Manager modal.
        // Call this in EVERY action whose page includes that modal.
        private async Task LoadActiveHotelsAsync()
        {
            var activeHotels = await _context.Hotel
                .Where(h => h.Status == HotelStatus.Active && h.Hotel_id != -1)
                .OrderBy(h => h.Hotel_name)
                .ToListAsync();

            ViewBag.Hotels = new SelectList(activeHotels, "Hotel_id", "Hotel_name");
        }

        // Active Hotel Managers for the "Hotel Manager" dropdown in the Edit Hotel modal.
        // The view filters this list so each hotel only sees its own managers.
        private async Task LoadManagersAsync()
        {
            ViewBag.Managers = await _context.User
                .Where(u => u.is_active == true && u.role == "Hotel Manager" && u.Hotel_id != -1)
                .OrderBy(u => u.Username)
                .ToListAsync();
        }
        // Same check you already use, shared by every Platform Admin page

        public async Task<IActionResult> Dashboard()
        {

            var vm = new PlatformDashboardViewModel
            {
                RegisteredHotels = await _context.Hotel.Where(h => h.Hotel_id != -1).CountAsync(),

                ActiveHotels = await _context.Hotel.Where(h => h.Hotel_id != -1).CountAsync(h => h.Status == HotelStatus.Active),

                SuspendedOrDeactivated = await _context.Hotel.CountAsync(h => h.Status == HotelStatus.Suspended ||
                h.Status == HotelStatus.Deactivated),

                HotelAdministrators = await _context.User.CountAsync(u => u.role == "Hotel Manager"),

                HotelStaff = await _context.User.CountAsync(u => u.role == "Hotel Staff"),

                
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

            await LoadActiveHotelsAsync();   
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> HotelManagement()
        {
            var hotels = await _context.Hotel
                .Where(h => h.Hotel_id != -1)   // hide the placeholder hotel
                .Include(h => h.User)
                .OrderByDescending(h => h.created_at)
                .ToListAsync();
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

            await LoadActiveHotelsAsync();
            await LoadManagersAsync();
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

            await LoadActiveHotelsAsync();  
            return View(accounts);
        }
    }
}