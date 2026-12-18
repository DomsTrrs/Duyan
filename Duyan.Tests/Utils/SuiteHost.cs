using Duyan.Data;
using Duyan.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Duyan.Tests.Utils;

public sealed class SuiteHost : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private SqliteTransaction? _transaction;
    public const string Password = "TestPassword123!";

    public SuiteHost()
    {
        _connection.Open();
        using var db = OpenDb();
        db.Database.EnsureCreated();
        db.Hotel.Add(new Hotel
        {
            Hotel_id = 1, Hotel_name = "Suite Hotel", Address = "1 Test Street",
            City = "Test City", Contact_number = "09171234567", email = "hotel@example.test",
            Check_in_time = TimeSpan.FromHours(14), Check_out_time = TimeSpan.FromHours(12)
        });
        db.SaveChanges();
        var hash = BCrypt.Net.BCrypt.HashPassword(Password);
        db.User.AddRange(
            new User { User_id = 1, First_name = "Test", Last_name = "Admin", Username = "admin",
                Email = "admin@example.test", Password_hash = hash, role_id = Roles.PlatformAdminId },
            new User { User_id = 2, Hotel_id = 1, First_name = "Test", Last_name = "Manager",
                Username = "manager", Email = "manager@example.test", Password_hash = hash,
                role_id = Roles.HotelManagerId });
        db.SaveChanges();
        db.RoomType.Add(new RoomType { room_type_id = 1, hotel_id = 1, type_name = "Standard",
            base_rate = 10000, max_occupancy = 2 });
        db.SaveChanges();
        db.Room.AddRange(
            new Room { room_id = 1, hotel_id = 1, room_type_id = 1, room_number = "101", room_status_id = RoomStatusIds.Ready },
            new Room { room_id = 2, hotel_id = 1, room_type_id = 1, room_number = "102", room_status_id = RoomStatusIds.Ready });
        db.Guest.Add(new Guest { Guest_Id = 1, hotel_id = 1, first_name = "Test", last_name = "Guest",
            email = "guest@example.test", contact_number = "09171234567", address = "Test address", created_at = DateTime.Now });
        db.SaveChanges();
        db.Reservation.Add(new Reservation { reservation_id = 1, guest_id = 1, room_id = 1,
            check_in_date = DateTime.Today, check_out_date = DateTime.Today.AddDays(1),
            number_of_guests = 2, total_cost = 10000, reservation_type_id = ReservationTypeIds.Online,
            reservation_status_id = ReservationStatusIds.Confirmed });
        db.SaveChanges();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
            services.AddScoped(provider =>
            {
                var db = new ApplicationDbContext(provider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());
                if (_transaction != null) db.Database.UseTransaction(_transaction);
                return db;
            });
        });
    }

    public ApplicationDbContext OpenDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options;
        var db = new ApplicationDbContext(options);
        if (_transaction != null) db.Database.UseTransaction(_transaction);
        return db;
    }

    public void BeginTest() => _transaction = _connection.BeginTransaction();

    public void EndTest()
    {
        _transaction?.Rollback();
        _transaction?.Dispose();
        _transaction = null;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
