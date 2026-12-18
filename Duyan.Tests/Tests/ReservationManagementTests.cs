using Duyan.Models;
using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[TestFixture]
[NonParallelizable]
[Category("ReservationManagement")]
public sealed class ReservationManagementTests : HotelTestBase
{
    [Test]
    public async Task TC_GM_02_UpdateGuestInformation()
    {
        await Login();
        Redirect(await Post("/Reservation/Edit", ("reservation_id", "1"), ("room_id", "1"),
            ("reservation_status_id", "1"), ("check_in_date", Today), ("check_out_date", Tomorrow),
            ("first_name", "Updated"), ("last_name", "Guest"), ("email", "updated@example.test"),
            ("contact_number", "09179990000")), "/HotelManager/ReservationManagement");
        var guest = Read(db => db.Guest.Single(g => g.Guest_Id == 1));
        Assert.That(guest.first_name, Is.EqualTo("Updated"));
        Assert.That(guest.last_name, Is.EqualTo("Guest"));
        Assert.That(guest.email, Is.EqualTo("updated@example.test"));
        Assert.That(guest.contact_number, Is.EqualTo("09179990000"));
    }

    [Test]
    public async Task TC_RES_05_CalculateReservationCost()
    {
        await Login();
        Redirect(await Post("/Reservation/CreateWalkIn", ("RoomTypeId", "1"), ("CheckIn", Future),
            ("CheckOut", FutureOut), ("FirstName", "Test"), ("LastName", "Guest"),
            ("Email", "guest@example.test"), ("ContactNumber", "09171234567")), "/HotelManager/ReservationManagement");
        var booking = Read(db => db.Reservation.Single(r => r.reservation_type_id == ReservationTypeIds.WalkIn));
        var rate = Read(db => db.RoomType.Single(t => t.room_type_id == 1).base_rate);
        Assert.That((booking.check_out_date - booking.check_in_date).Days, Is.EqualTo(2));
        Assert.That(booking.total_cost, Is.EqualTo(rate * 2));
    }
}
