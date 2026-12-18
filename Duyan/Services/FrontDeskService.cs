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

        public decimal Change { get; private set; } //for calculating change 

        public async Task<string?> CheckInAsync(int hotelId, CheckInViewModel vm)
        {
            await using var tx = _context.Database.CurrentTransaction == null
                ? await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable)
                : null;

            var reservation = await _context.Reservation
                .Include(r => r.Room)
                .Include(r => r.Guest)
                .FirstOrDefaultAsync(r => r.reservation_id == vm.reservation_id
                                       && r.Room!.hotel_id == hotelId);

            if (reservation == null) return "Reservation not found.";
            if (reservation.check_in_date.Date != DateTime.Today) return "This reservation is not for today.";
            if (reservation.reservation_status_id != ReservationStatusIds.Confirmed)
                return "This reservation can no longer be checked in.";
            if (reservation.Room!.room_status_id != RoomStatusIds.Ready) return "The room is not ready yet.";

            reservation.actual_check_in = DateTime.Now;
            reservation.Guest!.address = vm.address.Trim();
            reservation.reservation_status_id = ReservationStatusIds.CheckedIn;
            reservation.Room.room_status_id = RoomStatusIds.Occupied;

            try
            {
                await _context.SaveChangesAsync();
                if (tx != null) await tx.CommitAsync();
                return null;
            }
            catch (Exception ex) when (ex.GetBaseException() is MySqlConnector.MySqlException
            { ErrorCode: MySqlConnector.MySqlErrorCode.LockDeadlock })
            {
                return "This reservation was being updated. Check its status, then try again.";
            }
        }

        public async Task<string?> CheckOutAsync(int hotelId, int reservationId, decimal received, int paymentMethodId, decimal additionalCharges)
        {
            if (additionalCharges < 0) return "Additional charges cannot be negative.";

            await using var tx = _context.Database.CurrentTransaction == null
                ? await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable)
                : null;

            var stay = await _context.Reservation
                .FirstOrDefaultAsync(x => x.reservation_id == reservationId && x.reservation_status_id == ReservationStatusIds.CheckedIn);
            if (stay == null) return "Choose a checked-in room.";

            var room = await _context.Room
                .FirstOrDefaultAsync(r => r.room_id == stay.room_id && r.hotel_id == hotelId);
            if (room == null) return "Room not found.";

            var paid = await _context.Payment
                .Where(p => p.reservation_id == reservationId && p.payment_status_id == PaymentStatusIds.Paid)
                .SumAsync(p => (decimal?)p.amount) ?? 0;

            stay.total_cost += additionalCharges;
            var balance = stay.total_cost - paid;
            if (received < balance)
                return $"Total due is ₱{balance:N2}. Still unpaid: ₱{balance - received:N2}.";

            if (balance > 0) AddPayment(reservationId, balance, paymentMethodId);
            Change = received - balance;

            stay.reservation_status_id = ReservationStatusIds.CheckedOut;
            stay.actual_check_out = DateTime.Now;
            room.room_status_id = RoomStatusIds.Cleaning;

            await _context.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
            return null;
        }

        private void AddPayment(int reservationId, decimal amount, int paymentMethodId)
        {
            _context.Payment.Add(new Payment
            {
                reservation_id = reservationId,
                amount = amount,
                payment_method_id = paymentMethodId,
                payment_date = DateTime.Now,
                payment_status_id = PaymentStatusIds.Paid
            });
        }
    }
}
