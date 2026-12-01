using Duyan.Data;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Duyan.Models;
using Duyan.Models.ViewModels;

namespace Duyan.Controllers
{
    public class UserController : Controller
    {

        private readonly ApplicationDbContext _context;

        public UserController(ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index()  //CHANGABLE MORE ON FOR PLATFORM ADMIN MANAGING AND DELETING USERS
        {
            var users = await _context.User.ToListAsync();
            return View(users);
        }

        // GET: UserController/Create
        // FIX: this was missing, so there was no page to open the Create form
        // This Code snippet is actually not that needed
        [HttpGet]
        public IActionResult Create()
        {
            return RedirectToAction("Sign_Up", "Account"); 
        }

        // POST: UserController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SignUpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("~/Views/Account/Login.cshtml", new AuthPageViewModel { ShowSignUp = true, SignUp = model });
            }

            var email = model.Email.Trim().ToLower();
            var username = model.Username.Trim().ToLower();

            //Check if Username already exists
            if (await _context.User.AnyAsync(u => u.Username == username))
            {
                ModelState.AddModelError("Username", "Username already exists.");
                return View("~/Views/Account/Login.cshtml", new AuthPageViewModel { ShowSignUp = true, SignUp = model });
            }

            //Check if Email already exists
            if (await _context.User.AnyAsync(u => u.Email == email))
            {
                ModelState.AddModelError("Email", "Email already exists.");
                return View("~/Views/Account/Login.cshtml", new AuthPageViewModel { ShowSignUp = true, SignUp = model });
            }

   
            // The user is created HERE
            var user = new User
            {
                Hotel_id = model.Hotel_id,
                First_name = model.First_name,
                Last_name = model.Last_name,
                Username = model.Username,
                Email = email,
                Password_hash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                role = model.Role,
                is_active = true
            };

            _context.User.Add(user);
            await _context.SaveChangesAsync();
            return RedirectToAction("Login", "Account");
        }

        // GET: UserController/Edit/5
        public async Task<IActionResult> Edit(int id)  
        {
            // FIX: load the user so the form isn't empty
            var user = await _context.User.FindAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // POST: UserController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User user)
        {
            // Password isn't part of this form, don't fail validation because of it
            ModelState.Remove(nameof(Models.User.Password_hash));

            var email = user.Email.Trim().ToLower();

            // Check if email belongs to another user
            var existingUser = await _context.User
                .FirstOrDefaultAsync(u =>
                    u.Email == email &&
                    u.User_id != user.User_id);

            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "Email already exists.");
                return View(user);
            }

            if (ModelState.IsValid)
            {
                // FIX: update the real record field by field instead of _context.User.Update(user),
                // which overwrote Password_hash with an empty value.
                var dbUser = await _context.User.FindAsync(user.User_id);

                if (dbUser == null)
                {
                    return NotFound();
                }

                dbUser.First_name = user.First_name;
                dbUser.Last_name = user.Last_name;
                dbUser.Username = user.Username;
                dbUser.Email = email;
                dbUser.role = user.role;
                dbUser.is_active = user.is_active;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(user);
        }


        // POST: UserController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.User.FindAsync(id);

            if (user != null)
            {
                _context.User.Remove(user);

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
