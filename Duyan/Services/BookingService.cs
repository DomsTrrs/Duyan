using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Services
{
    public class BookingService
    {
        private readonly ApplicationDbContext _context;

        public BookingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public void LoadBookingLists(LoginViewModel model)
        {
            model.Hotel = _context.Hotel
                .Where(h => h.Status == "Active" && h.Hotel_id != -1)
                .ToList();

            model.RoomType = _context.RoomType.ToList();
        }

        // first free room of the chosen type
        public async Task<Room?> FindAvailableRoomAsync(
            int hotelId, int roomTypeId, DateTime checkIn, DateTime checkOut)
        {
            bool hotelOk = await _context.Hotel.AnyAsync(h =>
                h.Hotel_id == hotelId && h.Hotel_id != -1 && h.Status == "Active");
            if (!hotelOk) return null;

            return await _context.Room
                .Include(r => r.RoomType)
                .Where(r => r.hotel_id == hotelId
                         && r.room_type_id == roomTypeId
                         && r.room_status_id != RoomStatusIds.UnderMaintenance
                         && !_context.Reservation.Any(x =>
                                x.room_id == r.room_id
                                && x.reservation_status_id != ReservationStatusIds.Cancelled
                                && x.reservation_status_id != ReservationStatusIds.CheckedOut  
                                && x.check_in_date < checkOut
                                && x.check_out_date > checkIn))
                // Prefer a ready room for arrivals today. Future stays can use
                // any room that is not under maintenance and has no overlap.
                .OrderBy(r => checkIn.Date == DateTime.Today && r.room_status_id == RoomStatusIds.Ready ? 0 : 1)
                .ThenBy(r => r.room_number)
                .FirstOrDefaultAsync();
        }
    }
}
