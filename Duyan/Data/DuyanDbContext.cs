using Microsoft.EntityFrameworkCore;
using Duyan.Models;

namespace Duyan.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> User { get; set; }
        public DbSet<Hotel> Hotel { get; internal set; }
        public DbSet<RoomType> RoomType { get; set; }
        public DbSet<Room> Room { get; set; }
        public DbSet<ActivityLog> ActivityLog { get; set; }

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
        }
    }
}