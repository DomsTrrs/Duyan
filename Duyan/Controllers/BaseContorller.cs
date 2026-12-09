using Microsoft.AspNetCore.Mvc;
using Duyan.Data;
using Duyan.Models;

namespace Duyan.Controllers
{
    public abstract class BaseController : Controller
    {
        protected readonly ApplicationDbContext _context;

        protected BaseController(ApplicationDbContext context)
        {
            _context = context;
        }

        protected void LogActivity(string message)
        {
            _context.ActivityLog.Add(new ActivityLog
            {
                Message = message,
                created_at = DateTime.Now
            });
            _context.SaveChanges();
        }
    }
}