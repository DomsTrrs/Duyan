using Microsoft.EntityFrameworkCore;
using Duyan.Models;

namespace Duyan.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options): base(options) { }

        public DbSet<User> User { get; set; }
        public DbSet<Hotel> Hotel { get; internal set; }
        public DbSet<RoomType> RoomType { get; set; }
        public DbSet<Room> Room { get; set; }
        public DbSet<ActivityLog> ActivityLog { get; set; }
        public DbSet<Guest> Guest { get; set; }
        public DbSet<GuestPreference> GuestPreference { get; set; }
        public DbSet<Reservation> Reservation { get; set; }
        public DbSet<Payment> Payment { get; set; }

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
        }
    }
}