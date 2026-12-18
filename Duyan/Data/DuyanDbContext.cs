using Microsoft.EntityFrameworkCore;
using Duyan.Models;

namespace Duyan.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<User> User { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Hotel> Hotel { get; internal set; }
        public DbSet<RoomType> RoomType { get; set; }
        public DbSet<Room> Room { get; set; }
        public DbSet<ActivityLog> ActivityLog { get; set; }
        public DbSet<Guest> Guest { get; set; }
        public DbSet<GuestPreference> GuestPreference { get; set; }
        public DbSet<Reservation> Reservation { get; set; }
        public DbSet<Payment> Payment { get; set; }

        // Lookup tables
        public DbSet<ReservationType> ReservationType { get; set; }
        public DbSet<ReservationStatus> ReservationStatus { get; set; }
        public DbSet<RoomStatus> RoomStatus { get; set; }
        public DbSet<PaymentStatus> PaymentStatus { get; set; }
        public DbSet<PaymentMethod> PaymentMethod { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Each room belongs to one room type.
            // Restrict = the database will not silently delete rooms if a room type is removed.
            modelBuilder.Entity<Room>()
                .HasOne(r => r.RoomType)
                .WithMany()
                .HasForeignKey(r => r.room_type_id)
                .OnDelete(DeleteBehavior.Restrict);

            // No duplicate room numbers or type names inside one hotel
            modelBuilder.Entity<Room>()
                .HasIndex(r => new { r.hotel_id, r.room_number })
                .IsUnique();

            modelBuilder.Entity<RoomType>()
                .HasIndex(t => new { t.hotel_id, t.type_name })
                .IsUnique();

            // A reservation belongs to one room (rooms with history can't be deleted)
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Room)
                .WithMany()
                .HasForeignKey(r => r.room_id)
                .OnDelete(DeleteBehavior.Restrict);

            // Fast date-overlap checks and daily dashboard counts
            modelBuilder.Entity<Reservation>()
                .HasIndex(r => new { r.room_id, r.check_in_date, r.check_out_date });

            // Payments belong to one reservation
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Reservation)
                .WithMany(r => r.Payments)
                .HasForeignKey(p => p.reservation_id)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Guest>()
                .HasKey(g => g.Guest_Id);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Role).WithMany(r => r.Users)
                .HasForeignKey(u => u.role_id).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Role>().HasIndex(r => r.role_name).IsUnique();
            modelBuilder.Entity<Role>().HasData(
                new Role { role_id = Duyan.Models.Roles.PlatformAdminId, role_name = Duyan.Models.Roles.PlatformAdmin },
                new Role { role_id = Duyan.Models.Roles.HotelManagerId, role_name = Duyan.Models.Roles.HotelManager },
                new Role { role_id = Duyan.Models.Roles.HotelStaffId, role_name = Duyan.Models.Roles.HotelStaff });

            modelBuilder.Entity<GuestPreference>().HasKey(p => p.guest_id);
            modelBuilder.Entity<GuestPreference>()
                .HasOne(p => p.Guest).WithOne(g => g.GuestPreference)
                .HasForeignKey<GuestPreference>(p => p.guest_id)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Reservation>()
                .HasKey(r => r.reservation_id);

            modelBuilder.Entity<Reservation>()
                .Property(r => r.total_cost)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Payment>()
                .HasKey(p => p.payment_id);

            modelBuilder.Entity<Payment>()
                .Property(p => p.amount)
                .HasPrecision(10, 2);

            // Lookup relationships (a value in use can't be deleted)
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.ReservationType)
                .WithMany(t => t.Reservations)
                .HasForeignKey(r => r.reservation_type_id)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Room)
                .WithMany(room => room.Reservations)
                .HasForeignKey(r => r.room_id)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Room>()
                .HasOne(r => r.RoomStatus)
                .WithMany(s => s.Rooms)
                .HasForeignKey(r => r.room_status_id)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.PaymentStatus)
                .WithMany(s => s.Payments)
                .HasForeignKey(p => p.payment_status_id)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.PaymentMethod)
                .WithMany(m => m.Payments)
                .HasForeignKey(p => p.payment_method_id)
                .OnDelete(DeleteBehavior.Restrict);

            // Seed data
            modelBuilder.Entity<ReservationType>().HasData(
                new ReservationType { reservation_type_id = ReservationTypeIds.WalkIn, type_name = "Walk-In" },
                new ReservationType { reservation_type_id = ReservationTypeIds.Online, type_name = "Online" }
            );

            modelBuilder.Entity<ReservationStatus>().HasData(
                new ReservationStatus { reservation_status_id = ReservationStatusIds.Confirmed, status_name = "Confirmed" },
                new ReservationStatus { reservation_status_id = ReservationStatusIds.CheckedIn, status_name = "Checked-In" },
                new ReservationStatus { reservation_status_id = ReservationStatusIds.CheckedOut, status_name = "Checked-Out" },
                new ReservationStatus { reservation_status_id = ReservationStatusIds.Cancelled, status_name = "Cancelled" }
            );

            modelBuilder.Entity<RoomStatus>().HasData(
                new RoomStatus { room_status_id = RoomStatusIds.Ready, status_name = "Ready" },
                new RoomStatus { room_status_id = RoomStatusIds.Occupied, status_name = "Occupied" },
                new RoomStatus { room_status_id = RoomStatusIds.Cleaning, status_name = "Cleaning" },
                new RoomStatus { room_status_id = RoomStatusIds.UnderMaintenance, status_name = "Under Maintenance" }
            );

            modelBuilder.Entity<PaymentStatus>().HasData(
                new PaymentStatus { payment_status_id = PaymentStatusIds.Pending, status_name = "Pending" },
                new PaymentStatus { payment_status_id = PaymentStatusIds.Paid, status_name = "Verified" }
            );

            modelBuilder.Entity<PaymentMethod>().HasData(
                new PaymentMethod { payment_method_id = PaymentMethodIds.Cash, method_name = "Cash" },
                new PaymentMethod { payment_method_id = PaymentMethodIds.Card, method_name = "Card" },
                new PaymentMethod { payment_method_id = PaymentMethodIds.BankTransfer, method_name = "Bank Transfer" }
            );
        }
    }
}
