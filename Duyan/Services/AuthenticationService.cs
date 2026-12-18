using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Duyan.Services.Interfaces;

namespace Duyan.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly ApplicationDbContext _context;

        public AuthenticationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<User?> AuthenticateAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            username = username.Trim().ToLower();

            var user = await _context.User
                .FirstOrDefaultAsync(u => u.Username.ToLower() == username);

            if (user == null || !user.is_active)
            {
                return null;
            }

            // BCrypt, same as sign-up
            if (!BCrypt.Net.BCrypt.Verify(password, user.Password_hash))
            {
                return null;
            }

            return user;
        }

  

    }
}


/*if (password != user.Password_hash)
{
    return null;

if (!BCrypt.Net.BCrypt.Verify(password, user.Password_hash))
}*/
