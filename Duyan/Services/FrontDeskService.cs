using System.Data;
using Duyan.Data;
using Duyan.Models;
using Duyan.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Services
{
    public class FrontDeskService
    {
        private readonly ApplicationDbContext _context;

        public FrontDeskService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Returns an error message, or null on success
        public async Task<string?> CheckInAsync(int hotelId, CheckInViewModel vm)
        {
            var today = DateTime.Today;
            var checkOut = vm.CheckOutDate.Date;
            if (checkOut <= today) return "Check-out must be after today.";

            // Prevents two front desks from taking the same room at once
            await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var room = await _context.Room.Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.room_id == vm.RoomId && r.hotel_id == hotelId);
            if (room?.RoomType == null) return "Room not found.";
            if (room.status != RoomStatus.Ready) return $"Room is {room.status}.";
            if (vm.Guests > room.RoomType.max_occupancy) return "Too many guests for this room.";

            bool reserved = await _context.Reservation.AnyAsync(x => x.room_id == room.room_id
                && x.status != "Cancelled" && x.status != "Checked-Out"
                && x.check_in_date < checkOut && x.check_out_date > today);
            if (reserved) return "Room is reserved during those dates.";

            var total = room.RoomType.base_rate * (checkOut - today).Days;
            if (vm.AmountPaid > total) return "Payment is more than the total.";

            // Reuse the guest if this email already exists in this hotel
            var email = vm.Email.Trim();
            var guest = await _context.Guest
                .FirstOrDefaultAsync(g => g.hotel_id == hotelId && g.email == email);

            if (guest == null)
            {
                guest = new Guest
                {
                    Guest_Id = 0,
                    hotel_id = hotelId,
                    first_name = vm.FirstName.Trim(),
                    last_name = vm.LastName.Trim(),
                    email = email,
                    contact_number = vm.ContactNumber.Trim(),
                    address = vm.Address.Trim(),
                    created_at = DateTime.Now
                };
                _context.Guest.Add(guest);
                await _context.SaveChangesAsync(); // generates Guest_Id
            }

            var reservation = new Reservation
            {
                reservation_id = 0,
                guest_id = guest.Guest_Id,
                room_id = room.room_id,
                check_in_date = today,
                check_out_date = checkOut,
                number_of_guests = vm.Guests,
                total_cost = total,
                status = "Checked-In",
                actual_check_in = DateTime.Now,
                actual_check_out = new DateTime(1970, 1, 1), // placeholder until check-out
                created_at = DateTime.Now
            };
            _context.Reservation.Add(reservation);
            room.status = RoomStatus.Occupied;
            await _context.SaveChangesAsync(); // generates reservation_id

            if (vm.AmountPaid > 0)
            {
                AddPayment(reservation.reservation_id, vm.AmountPaid, vm.PaymentMethod);
                await _context.SaveChangesAsync();
            }

            await tx.CommitAsync();
            return null;
        }

        public async Task<string?> CheckOutAsync(int hotelId, int reservationId, decimal received, string method)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var stay = await _context.Reservation
                .FirstOrDefaultAsync(x => x.reservation_id == reservationId && x.status == "Checked-In");
            if (stay == null) return "Choose a checked-in room.";

            var room = await _context.Room
                .FirstOrDefaultAsync(r => r.room_id == stay.room_id && r.hotel_id == hotelId);
            if (room == null) return "Room not found.";

            var paid = await _context.Payment
                .Where(p => p.reservation_id == reservationId && p.payment_status == "Verified")
                .SumAsync(p => (decimal?)p.amount) ?? 0;

            var balance = stay.total_cost - paid;
            if (received < balance) return $"₱{balance - received:N2} is still unpaid.";
            if (balance > 0) AddPayment(reservationId, balance, method);

            stay.status = "Checked-Out";
            stay.actual_check_out = DateTime.Now;
            room.status = RoomStatus.Cleaning;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return null;
        }

        private void AddPayment(int reservationId, decimal amount, string method)
        {
            _context.Payment.Add(new Payment
            {
                payment_id = 0,
                reservation_id = reservationId,
                amount = amount,
                payment_method = method,
                payment_date = DateTime.Now,
                payment_status = "Verified"
            });
        }
    }
}