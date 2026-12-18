using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Tests;

[TestFixture]
[Order(5)]
[NonParallelizable]
public sealed class PublicBookingTests : BaseTest
{
    private readonly List<string> _createdGuests = new();

    [SetUp]
    public void ResetCreatedGuests() => _createdGuests.Clear();

    [TearDown]
    public async Task CancelCreatedReservations()
    {
        if (_createdGuests.Count == 0) return;
        await LoginAsManagerAsync();
        var reservations = new ReservationManagementPage(Page);
        foreach (var guest in _createdGuests)
            await reservations.CancelReservationAsync(guest);
    }

    [Test]
    public async Task TC_GM_01_RegisterGuestThroughBooking()
    {
        var firstName = $"TestGuest{RunId}";
        _createdGuests.Add($"{firstName} One");
        await new PublicBookingPage(Page).SubmitBookingAsync(TestSettings.HotelId, TestSettings.RoomTypeId,
            CheckIn, CheckOut, firstName, "One", $"guest{RunId}@example.test");
        Assert.That(await Page.GetByText("Reservation placed!").IsVisibleAsync(), Is.True);
    }

    [Test]
    public async Task TC_RES_01_PreventUnavailableRoomBooking()
    {
        var booking = new PublicBookingPage(Page);

        await booking.StartBookingAsync(
            TestSettings.HotelId,
            TestSettings.UnavailableRoomTypeId,
            CheckIn,
            CheckOut);

        await booking.SubmitGuestAsync(
            "Unavailable",
            "Test",
            $"unavailable{RunId}@example.test");

        var bookingError = Page.Locator(
            ".status-note--err.is-shown[role='alert']");

        await bookingError.WaitForAsync(
            new() { State = WaitForSelectorState.Visible });

        Assert.That(
            await bookingError.InnerTextAsync(),
            Does.Contain("No room of that type is available for those dates."),
            "DUYAN_TEST_UNAVAILABLE_ROOM_TYPE_ID must refer to a room type with no rooms available at the selected hotel.");
    }

    [Test]
    public async Task TC_RES_02_CreateReservation()
    {
        var firstName = $"Online{RunId}";
        _createdGuests.Add($"{firstName} Guest");
        await new PublicBookingPage(Page).SubmitBookingAsync(TestSettings.HotelId, TestSettings.RoomTypeId,
            CheckIn, CheckOut, firstName, "Guest", $"online{RunId}@example.test");
        Assert.That(await Page.GetByText("Reservation placed!").IsVisibleAsync(), Is.True);
    }

    [Test]
    public async Task TC_RES_03_PreventOverlappingReservations()
    {
        var runId = RunId;
        var firstName = $"First{runId}";
        var secondName = $"Second{runId}";
        var thirdName = $"Third{runId}";

        _createdGuests.Add($"{firstName} Guest");
        _createdGuests.Add($"{secondName} Guest");
        _createdGuests.Add($"{thirdName} Guest");

        // Use a fresh future date window so old test bookings at the shared
        // CheckIn/CheckOut dates don't consume this room type's inventory.
        var checkIn = DateTime.Today.AddDays(180 + Random.Shared.Next(0, 180));
        var checkOut = checkIn.AddDays(2);

        var booking = new PublicBookingPage(Page);

        await booking.SubmitBookingAsync(
            TestSettings.HotelId,
            TestSettings.OverlapRoomTypeId,
            checkIn,
            checkOut,
            firstName,
            "Guest",
            $"overlap1{runId}@example.test");

        var successNotice = Page.Locator(".status-note--ok.is-shown[role='status']");
        await successNotice.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Assert.That(await successNotice.InnerTextAsync(), Does.Contain("Reservation placed!"));

        await booking.SubmitBookingAsync(
            TestSettings.HotelId,
            TestSettings.OverlapRoomTypeId,
            checkIn,
            checkOut,
            secondName,
            "Guest",
            $"overlap2{runId}@example.test");

        await successNotice.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Assert.That(await successNotice.InnerTextAsync(), Does.Contain("Reservation placed!"),
            "The second reservation should succeed; the selected room type needs two available rooms.");

        await booking.SubmitBookingAsync(
            TestSettings.HotelId,
            TestSettings.OverlapRoomTypeId,
            checkIn,
            checkOut,
            thirdName,
            "Guest",
            $"overlap3{runId}@example.test");

        var bookingError = Page.Locator(".status-note--err.is-shown[role='alert']");
        await bookingError.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Assert.That(
            await bookingError.InnerTextAsync(),
            Does.Contain("No room of that type is available for those dates."));
    }

    [Test]
    public async Task TC_RES_04_RejectInvalidReservationDates()
    {
        var booking = new PublicBookingPage(Page);
        await booking.StartBookingAsync(TestSettings.HotelId, TestSettings.RoomTypeId,
            CheckIn, CheckIn.AddDays(-1));
        var message = await Page.Locator("#CheckOutDate").EvaluateAsync<string>("el => el.validationMessage");
        Assert.That(message, Does.Contain("Check-out must be after check-in."));
        Assert.That(await Page.Locator("[data-pane='form']").IsVisibleAsync(), Is.False);
    }
}
