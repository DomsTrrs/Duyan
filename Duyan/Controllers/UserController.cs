using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Controllers
{
    public class UserController : BaseController
    {
        // Must match the values saved in the DB
        private const string PlatformAdminRole = "Platform Admin";
        private const string HotelManagerRole = "Hotel Manager";
        private const string HotelStaffRole = "Hotel Staff";

        public UserController(ApplicationDbContext context) : base(context) { }

        // Must match the keys your login stores in Session
        private string? CurrentRole => HttpContext.Session.GetString("Role");
        private int CurrentUserId => HttpContext.Session.GetInt32("UserId") ?? -1;
        private int CurrentHotelId => int.TryParse(HttpContext.Session.GetString("HotelId"), out var id) ? id : -1;

        private bool IsAdmin => CurrentRole == PlatformAdminRole;
        private bool IsManager => CurrentRole == HotelManagerRole;

        // Only Platform Admins and Hotel Managers (with a real hotel) can use this controller
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!IsAdmin && !(IsManager && CurrentHotelId > 0))
            {
                context.Result = StatusCode(StatusCodes.Status403Forbidden);
                return;
            }

            base.OnActionExecuting(context);
        }

        // Admin can manage any account; a manager only staff of their own hotel
        private bool CanManage(User user) =>
            user.User_id > 0 &&
            (IsAdmin || (user.role == HotelStaffRole && user.Hotel_id == CurrentHotelId));

        // Sends each role back to its own page with a message
        private IActionResult BackToPage(string? error = null, string? success = null,
                                         int? editId = null, string adminAction = "Dashboard")
        {
            if (error != null) TempData["Error"] = error;
            if (success != null) TempData["Success"] = success;

            object? route = editId == null ? null : new { editManagerId = editId };

            return IsAdmin
                ? RedirectToAction(adminAction, "PlatformAdmin", route)
                : RedirectToAction("Dashboard", "HotelManager", route); 
        }

        // Dropdown of ACTIVE hotels (placeholder -1 is hidden). A manager only gets their own.
        private async Task LoadActiveHotelsAsync(int? selectedId = null)
        {
            var query = _context.Hotel
                .Where(h => h.Status == HotelStatus.Active && h.Hotel_id != -1);

            if (!IsAdmin)
            {
                int hotelId = CurrentHotelId;
                query = query.Where(h => h.Hotel_id == hotelId);
            }

            var hotels = await query.OrderBy(h => h.Hotel_name).ToListAsync();
            ViewBag.Hotels = new SelectList(hotels, "Hotel_id", "Hotel_name", selectedId);
        }

        public async Task<IActionResult> Index()
        {
            IQueryable<User> query = _context.User.Where(u => u.User_id > 0);

            if (!IsAdmin)
            {
                int hotelId = CurrentHotelId;
                query = query.Where(u => u.Hotel_id == hotelId && u.role_id == Roles.HotelStaffId);
            }

            return View(await query.ToListAsync());
        }

        // POST: UserController/Create  (Register Manager / Register Staff modal)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SignUpViewModel model)
        {
            // A manager can only create staff in their own hotel, whatever the form sends
            if (IsManager)
            {
                model.Hotel_id = CurrentHotelId;
                model.Role = HotelStaffRole;
                ModelState.Remove(nameof(model.Hotel_id));
                ModelState.Remove(nameof(model.Role));
            }

            var normalizedRole = Roles.Normalize(model.Role);
            if (normalizedRole == null)
                return BackToPage(error: "Please select a valid role.", adminAction: "HotelManagement");
            model.Role = normalizedRole;

            if (!ModelState.IsValid)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));

                return BackToPage(error: firstError ?? "Please fill in all required fields.", adminAction: "HotelManagement");
            }

            bool hotelOk = await _context.Hotel.AnyAsync(h =>
                h.Hotel_id == model.Hotel_id &&
                h.Status == HotelStatus.Active &&
                h.Hotel_id != -1);

            if (!hotelOk)
                return BackToPage(error: "Please select a valid, active hotel.", adminAction: "HotelManagement");

            var email = model.Email.Trim().ToLower();
            var username = model.Username.Trim().ToLower();

            if (await _context.User.AnyAsync(u => u.Username == username))
                return BackToPage(error: "Username already exists.", adminAction: "HotelManagement");

            if (await _context.User.AnyAsync(u => u.Email == email))
                return BackToPage(error: "Email already exists.", adminAction: "HotelManagement");

            var user = new User
            {
                Hotel_id = model.Hotel_id,
                First_name = model.First_name,
                Last_name = model.Last_name,
                Username = model.Username.Trim(),
                Email = email,
                Password_hash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                role = model.Role,
                role_id = model.Role == PlatformAdminRole ? Roles.PlatformAdminId : model.Role == HotelManagerRole ? Roles.HotelManagerId : Roles.HotelStaffId,
                is_active = true
            };

            _context.User.Add(user);
            await _context.SaveChangesAsync();

            LogActivity($"Registered {user.role} {user.First_name} {user.Last_name}");

            return BackToPage(success: $"{user.role} account \"{user.Username}\" was created.");
        }



        // POST: UserController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User user)
        {
            // Check the STORED record, not the posted values
            var dbUser = await _context.User.FindAsync(user.User_id);

            if (dbUser == null || !CanManage(dbUser))
                return NotFound();

            // Password isn't part of this form
            ModelState.Remove(nameof(Models.User.Password_hash));

            // A manager can't change a staff member's role or hotel
            if (IsManager)
            {
                user.role = HotelStaffRole;
                user.Hotel_id = CurrentHotelId;
                ModelState.Remove(nameof(Models.User.role));
                ModelState.Remove(nameof(Models.User.Hotel_id));
            }

            var normalizedRole = Roles.Normalize(user.role);
            if (normalizedRole == null)
                return BackToPage(error: "Please select a valid role.", editId: user.User_id);
            user.role = normalizedRole;

            await LoadActiveHotelsAsync(user.Hotel_id);

            var email = user.Email?.Trim().ToLower() ?? "";
            var username = user.Username?.Trim() ?? "";
            var usernameLower = username.ToLower();

            if (await _context.User.AnyAsync(u => u.Email == email && u.User_id != user.User_id))
                return BackToPage(error: "Email already exists.", editId: user.User_id);

            if (await _context.User.AnyAsync(u => u.Username == usernameLower && u.User_id != user.User_id))
                return BackToPage(error: "Username already exists.", editId: user.User_id);

            // Platform Admins have no hotel (-1); everyone else needs a valid, active hotel
            if (user.role != PlatformAdminRole)
            {
                bool hotelOk = await _context.Hotel.AnyAsync(h =>
                    h.Hotel_id == user.Hotel_id &&
                    h.Status == HotelStatus.Active &&
                    h.Hotel_id != -1);

                if (!hotelOk)
                    ModelState.AddModelError("Hotel_id", "Please select a valid, active hotel.");
            }

            if (!ModelState.IsValid)
            {
                var errors = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));

                return BackToPage(error: errors, editId: user.User_id);
            }

            // Field by field, so Password_hash is not overwritten
            dbUser.First_name = user.First_name;
            dbUser.Last_name = user.Last_name;
            dbUser.Username = username;
            dbUser.Email = email;
            dbUser.role = user.role;
            dbUser.role_id = user.role == PlatformAdminRole ? Roles.PlatformAdminId : user.role == HotelManagerRole ? Roles.HotelManagerId : Roles.HotelStaffId;
            dbUser.Hotel_id = user.role == PlatformAdminRole ? -1 : user.Hotel_id;
            dbUser.is_active = user.is_active;

            await _context.SaveChangesAsync();

            LogActivity($"Updated account of {dbUser.First_name} {dbUser.Last_name}");

            return BackToPage(success: "Account updated.");
        }

        // POST: UserController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.User.FindAsync(id);

            // Also blocks the -1 placeholder and accounts from other hotels
            if (user == null || !CanManage(user))
                return BackToPage(error: "Account not found.");

            if (user.User_id == CurrentUserId)
                return BackToPage(error: "You can't delete your own account.");

            var deletedName = $"{user.First_name} {user.Last_name}";

            // The manager foreign key is nullable. Clear it before deleting the account.
            var hotels = await _context.Hotel.Where(h => h.User_id == id).ToListAsync();
            foreach (var hotel in hotels)
            {
                hotel.User_id = null;
            }

            _context.User.Remove(user);
            await _context.SaveChangesAsync();

            LogActivity($"Deleted account of {deletedName}");

            return BackToPage(success: "Account deleted.");
        }
    }
}
