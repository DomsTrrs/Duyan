using Duyan.Models;
using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[TestFixture]
[NonParallelizable]
[Category("PublicBooking")]
public sealed class PublicBookingTests : HotelTestBase
{
    [Test]
    public async Task TC_GM_01_RegisterGuestThroughBooking()
    {
        Redirect(await Book(Future, FutureOut, "NewGuest"), "/");
        var guest = Read(db => db.Guest.Single(g => g.email == "newguest@example.test"));
        Assert.That(guest.first_name, Is.EqualTo("NewGuest"));
        Assert.That(guest.last_name, Is.EqualTo("Guest"));
        Assert.That(guest.contact_number, Is.EqualTo("09171234567"));
        Assert.That(Read(db => db.Reservation.Any(r => r.guest_id == guest.Guest_Id)), Is.True);
    }

    [Test]
    public async Task TC_RES_01_PreventUnavailableRoomBooking()
    {
        await Book(Today, Tomorrow);
        var html = await Follow(await Book(Today, Tomorrow), "/");
        Assert.That(html, Does.Contain("No room of that type is available for those dates."));
        Assert.That(Read(db => db.Reservation.Count(r => r.check_in_date == DateTime.Today)), Is.EqualTo(2));
        Assert.That(Read(db => db.Guest.Count()), Is.EqualTo(1));
    }

    [Test]
    public async Task TC_RES_02_CreateReservation()
    {
        Redirect(await Book(Future, FutureOut), "/");
        var booking = Read(db => db.Reservation.Single(r => r.check_in_date == DateTime.Today.AddDays(90)));
        Assert.That(booking.total_cost, Is.EqualTo(20000m));
        Assert.That(booking.check_out_date, Is.EqualTo(DateTime.Today.AddDays(92)));
        Assert.That(booking.guest_id, Is.EqualTo(1));
        Assert.That(booking.reservation_status_id, Is.EqualTo(ReservationStatusIds.Confirmed));
        Assert.That(booking.reservation_type_id, Is.EqualTo(ReservationTypeIds.Online));
    }

    [Test]
    public async Task TC_RES_03_PreventOverlappingReservations()
    {
        await Book(Future, FutureOut);
        await Book(Future, FutureOut);
        var html = await Follow(await Book(Future, FutureOut), "/");
        Assert.That(html, Does.Contain("No room of that type is available for those dates."));
        var rooms = Read(db => db.Reservation.Where(r => r.check_in_date == DateTime.Today.AddDays(90))
            .Select(r => r.room_id).ToList());
        Assert.That(rooms, Has.Count.EqualTo(2));
        Assert.That(rooms.Distinct().Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task TC_RES_04_RejectInvalidReservationDates()
    {
        var html = await Follow(await Book(FutureOut, Future), "/");
        Assert.That(html, Does.Contain("Invalid dates."));
        Assert.That(Read(db => db.Reservation.Count()), Is.EqualTo(1));
    }
}
