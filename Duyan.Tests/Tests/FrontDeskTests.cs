using Duyan.Models;
using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[TestFixture]
[NonParallelizable]
[Category("FrontDesk")]
public sealed class FrontDeskTests : HotelTestBase
{
    [Test]
    public async Task TC_CICO_01_ProcessCheckIn()
    {
        await LoginAsStaff();
        Redirect(await CheckIn(), "/HotelStaff/Hotel_Staff");
        var stay = Read(db => db.Reservation.Single(r => r.reservation_id == 1));
        Assert.That(stay.reservation_status_id, Is.EqualTo(ReservationStatusIds.CheckedIn));
        Assert.That(stay.actual_check_in, Is.Not.Null);
        Assert.That(Read(db => db.Room.Single(r => r.room_id == 1).room_status_id), Is.EqualTo(RoomStatusIds.Occupied));
    }

    [Test]
    public async Task TC_CICO_02_RequireIdCheckbox()
    {
        await LoginAsStaff();
        var html = await _client.GetStringAsync("/HotelStaff/Hotel_Staff");
        Assert.That(html, Does.Contain(@"type=""checkbox"" required").And.Contain("I checked the guest's valid ID"));
        var rejected = await Post("/CheckIn/Create", ("reservation_id", "1"), ("address", ""));
        Redirect(rejected, "/HotelStaff/Hotel_Staff");
        Assert.That(Read(db => db.Reservation.Single(r => r.reservation_id == 1).reservation_status_id),
            Is.EqualTo(ReservationStatusIds.Confirmed));
        Assert.That(Read(db => db.Room.Single(r => r.room_id == 1).room_status_id), Is.EqualTo(RoomStatusIds.Ready));
    }

    [Test]
    public async Task TC_CICO_03_ProcessCheckOut()
    {
        await LoginAsStaff();
        Redirect(await CheckIn(), "/HotelStaff/Hotel_Staff");
        Redirect(await CheckOut(), "/HotelStaff/Hotel_Staff");
        var stay = Read(db => db.Reservation.Single(r => r.reservation_id == 1));
        Assert.That(stay.reservation_status_id, Is.EqualTo(ReservationStatusIds.CheckedOut));
        Assert.That(stay.actual_check_out, Is.Not.Null);
        Assert.That(Read(db => db.Room.Single(r => r.room_id == 1).room_status_id), Is.EqualTo(RoomStatusIds.Cleaning));
    }

    [Test]
    public async Task TC_PAY_01_RecordGuestPayment()
    {
        await LoginAsStaff();
        await CheckIn();
        Redirect(await CheckOut(), "/HotelStaff/Hotel_Staff");
        var payment = Read(db => db.Payment.Single(p => p.reservation_id == 1));
        Assert.That(payment.amount, Is.EqualTo(10000m));
        Assert.That(payment.payment_method_id, Is.EqualTo(PaymentMethodIds.Cash));
        Assert.That(payment.payment_status_id, Is.EqualTo(PaymentStatusIds.Paid));
        Assert.That(payment.payment_date.Date, Is.EqualTo(DateTime.Today));
    }

    [Test]
    public async Task TC_PAY_02_CalculateRemainingPaymentBalance()
    {
        await LoginAsStaff();
        await CheckIn();
        using (var db = _host.OpenDb())
        {
            db.Payment.Add(new Payment { reservation_id = 1, amount = 2500m,
                payment_method_id = PaymentMethodIds.Cash, payment_status_id = PaymentStatusIds.Paid,
                payment_date = DateTime.Now });
            db.SaveChanges();
        }
        var html = await _client.GetStringAsync("/HotelStaff/Hotel_Staff");
        Assert.That(html, Does.Contain("Already paid: ₱2,500.00").And.Contain("Balance: ₱7,500.00"));
        Redirect(await Post("/CheckOut/Create", ("ReservationId", "1"), ("Received", "7500"),
            ("AdditionalCharges", "0"), ("PaymentMethodId", "1")), "/HotelStaff/Hotel_Staff");
        Assert.That(Read(db => db.Payment.Where(p => p.reservation_id == 1).Sum(p => p.amount)), Is.EqualTo(10000m));
        Assert.That(Read(db => db.Reservation.Single(r => r.reservation_id == 1).reservation_status_id),
            Is.EqualTo(ReservationStatusIds.CheckedOut));
    }
}
