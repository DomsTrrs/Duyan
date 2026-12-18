using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Tests;

[TestFixture]
[Order(8)]
[NonParallelizable]
public sealed class FrontDeskTests : BaseTest
{
    private string _guestName = null!;
    private string _roomNumber = null!;
    private string _reservationId = null!;
    private bool _seedCreated;

    [SetUp]
    public async Task SeedSameDayReservation()
    {
        _seedCreated = false;
        _reservationId = string.Empty;
        _roomNumber = string.Empty;

        var firstName = $"FrontDesk{RunId}";
        _guestName = $"{firstName} Test";
        var email = $"{firstName}@example.test";

        var booking = new PublicBookingPage(Page);

        await booking.SubmitBookingAsync(
            TestSettings.HotelId,
            TestSettings.RoomTypeId,
            DateTime.Today,
            DateTime.Today.AddDays(1),
            firstName,
            "Test",
            email);

        var bookingNotice = Page.Locator(
            ".status-note--ok.is-shown[role='status']");

        await bookingNotice.WaitForAsync(
            new() { State = WaitForSelectorState.Visible });

        Assert.That(
            await bookingNotice.InnerTextAsync(),
            Does.Contain("Reservation placed!"),
            "The test setup must create a reservation for today.");

        _seedCreated = true;

        await LoginAsManagerAsync();

        var reservations = new ReservationManagementPage(Page);
        _roomNumber = await reservations.ReadRoomNumberAsync(_guestName);
        _reservationId = await reservations.ReadReservationIdAsync(_guestName);

        await Page.GotoAsync(
            $"{TestSettings.BaseUrl}/HotelManager/Dashboard");

        var testName = TestContext.CurrentContext.Test.Name;

        if (testName.Contains("TC_CICO_03", StringComparison.Ordinal)
            || testName.Contains("TC_PAY_01", StringComparison.Ordinal)
            || testName.Contains("TC_PAY_02", StringComparison.Ordinal))
        {
            await CheckInSeededReservationAsync();
        }
    }

    [TearDown]
    public async Task CleanSameDayReservation()
    {
        if (!_seedCreated) return;

        var reservations = new ReservationManagementPage(Page);
        var rowText = await reservations.ReadReservationRowAsync(_guestName);
        if (rowText.Contains("Confirmed", StringComparison.OrdinalIgnoreCase))
        {
            await reservations.CancelReservationAsync(_guestName);
        }
        else if (rowText.Contains("Checked-In", StringComparison.OrdinalIgnoreCase)
                 || rowText.Contains("Checked In", StringComparison.OrdinalIgnoreCase))
        {
            await Page.GotoAsync($"{TestSettings.BaseUrl}/HotelManager/Dashboard");
            await Page.Locator("a.hd-quick--out").ClickAsync();
            var modal = Page.Locator("#CheckOutModal");
            var stay = modal.Locator($"#stay-{_reservationId}");
            await stay.CheckAsync();
            await modal.Locator("[name='Received']").FillAsync("999999");
            await modal.GetByRole(AriaRole.Button, new() { Name = "Confirm check-out" }).ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        }

        await new RoomManagementPage(Page).EditRoomStatusAsync(_roomNumber, "Ready");
    }

    private async Task CheckInSeededReservationAsync()
    {
        await Page.Locator("a.hd-quick--in").ClickAsync();
        var modal = Page.Locator("#CheckInModal");
        var reservation = modal.Locator($"#res-{_reservationId}");
        await reservation.CheckAsync();
        await modal.Locator("input[type='checkbox'][required]").CheckAsync();
        await modal.GetByRole(AriaRole.Button, new() { Name = "Confirm check-in" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    [Test, Order(1)]
    public async Task TC_CICO_01_ProcessCheckIn()
    {
        await Page.Locator("a.hd-quick--in").ClickAsync();
        var modal = Page.Locator("#CheckInModal");
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        var reservation = modal.Locator($"#res-{_reservationId}:enabled");
        Assert.That(await reservation.CountAsync(), Is.GreaterThan(0), "No eligible reservation is available to check in.");
        await reservation.CheckAsync();
        await modal.Locator("input[type='checkbox'][required]").CheckAsync();
        await modal.GetByRole(AriaRole.Button, new() { Name = "Confirm check-in" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        Assert.That(await Page.GetByText("Guest checked in successfully!").IsVisibleAsync(), Is.True);
    }

    [Test, Order(2)]
    public async Task TC_CICO_02_RequireIdCheckbox()
    {
        await Page.Locator("a.hd-quick--in").ClickAsync();
        var modal = Page.Locator("#CheckInModal");
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        var reservation = modal.Locator($"#res-{_reservationId}:enabled");
        Assert.That(await reservation.CountAsync(), Is.GreaterThan(0), "No eligible reservation is available for the checkbox test.");
        await reservation.CheckAsync();
        var checkbox = modal.Locator("input[type='checkbox'][required]");
        Assert.That(await checkbox.IsCheckedAsync(), Is.False);
        await modal.GetByRole(AriaRole.Button, new() { Name = "Confirm check-in" }).ClickAsync();
        Assert.That(await modal.IsVisibleAsync(), Is.True);
    }

    [Test, Order(3)]
    public async Task TC_CICO_03_ProcessCheckOut()
    {
        await Page.Locator("a.hd-quick--out").ClickAsync();
        var modal = Page.Locator("#CheckOutModal");
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        var stay = modal.Locator($"#stay-{_reservationId}");
        Assert.That(await stay.CountAsync(), Is.GreaterThan(0), "No checked-in reservation is available to check out.");
        await stay.CheckAsync();
        await modal.Locator("[name='Received']").FillAsync("999999");
        await modal.GetByRole(AriaRole.Button, new() { Name = "Confirm check-out" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        Assert.That(await Page.GetByText("Guest checked out successfully!").IsVisibleAsync(), Is.True);
    }

    [Test, Order(4)]
    public async Task TC_PAY_01_RecordGuestPayment()
    {
        await Page.Locator("a.hd-quick--out").ClickAsync();
        var modal = Page.Locator("#CheckOutModal");
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        var stay = modal.Locator($"#stay-{_reservationId}");
        Assert.That(await stay.CountAsync(), Is.GreaterThan(0), "No checked-in reservation is available to record payment for.");
        await stay.CheckAsync();
        await modal.Locator("[name='Method']").SelectOptionAsync("Cash");
        await modal.Locator("[name='Received']").FillAsync("999999");
        await modal.GetByRole(AriaRole.Button, new() { Name = "Confirm check-out" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        Assert.That(await Page.GetByText("Guest checked out successfully!").IsVisibleAsync(), Is.True);
    }

    [Test, Order(5)]
    public async Task TC_PAY_02_ShowRemainingBalance()
    {
        await Page.Locator("a.hd-quick--out").ClickAsync();
        var modal = Page.Locator("#CheckOutModal");
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        var stay = modal.Locator($"#stay-{_reservationId}");
        Assert.That(await stay.CountAsync(), Is.GreaterThan(0), "No checked-in reservation is available to display a balance for.");
        await stay.CheckAsync();
        var details = modal.Locator($".detail-{_reservationId}");
        await details.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        var detailText = await details.InnerTextAsync();
        Assert.That(detailText, Does.Contain("Balance:"));
        Assert.That(detailText, Does.Contain("Already paid:"));
    }
}
