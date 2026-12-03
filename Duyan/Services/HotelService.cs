using Duyan.Data;
using Duyan.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Services
{
    public class HotelService
    {
        private readonly ApplicationDbContext _context;

        public HotelService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<SelectList> GetActiveHotelsAsync(int? selectedId = null)
        {
            var hotels = await _context.Hotel
                .Where(h => h.Status == "Active" && h.Hotel_id != -1)
                .OrderBy(h => h.Hotel_name)
                .Select(h => new { h.Hotel_id, h.Hotel_name })
                .ToListAsync();

            return new SelectList(hotels, "Hotel_id", "Hotel_name", selectedId);
        }
    }
}
