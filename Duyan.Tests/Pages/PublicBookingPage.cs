using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Pages;

public sealed class PublicBookingPage
{
    private readonly IPage _page;

    public PublicBookingPage(IPage page) => _page = page;

    public async Task OpenAsync() =>
        await _page.GotoAsync($"{TestSettings.BaseUrl}/Account/Login");

    public async Task StartBookingAsync(
        string hotelId, string roomTypeId, DateTime checkIn, DateTime checkOut)
    {
        await OpenAsync();
        await _page.Locator("#HotelId").SelectOptionAsync(hotelId);
        await _page.Locator("#RoomTypeId").SelectOptionAsync(roomTypeId);
        await _page.Locator("#CheckInDate").FillAsync(checkIn.ToString("yyyy-MM-dd"));
        await _page.Locator("#CheckOutDate").FillAsync(checkOut.ToString("yyyy-MM-dd"));

        await _page.GetByRole(
            AriaRole.Button,
            new() { Name = "Proceed to Booking" }).ClickAsync();

        // Invalid dates are rejected by login.js on the teaser pane and never
        // reveal the guest-details pane.
        if (checkOut <= checkIn)
            return;

        // The inactive panes remain in the DOM and can still report as visible
        // while the card is animating. Wait for the form pane to become active
        // before filling it or the submit handler will stay in the teaser state.
        await _page.Locator("body[data-state='form'] .pane[data-pane='form'].is-active")
            .WaitForAsync(new() { State = WaitForSelectorState.Visible });
    }

    public async Task SubmitGuestAsync(
        string firstName, string lastName, string email)
    {
        await _page.Locator("#FirstName").FillAsync(firstName);
        await _page.Locator("#LastName").FillAsync(lastName);
        await _page.Locator("#Email").FillAsync(email);
        await _page.Locator("#ContactNumber").FillAsync("09171234567");
        await _page.Locator("#Address").FillAsync("Test address");

        var createResponseTask = _page.WaitForResponseAsync(response =>
            response.Request.Method == "POST"
            && new Uri(response.Url).AbsolutePath.EndsWith(
                "/Reservation/Create",
                StringComparison.OrdinalIgnoreCase));

        await _page.GetByRole(AriaRole.Button, new() { Name = "Reserve" })
            .ClickAsync();

        var createResponse = await createResponseTask;
        if (createResponse.Status >= 400)
        {
            throw new InvalidOperationException(
                $"Reservation request failed with HTTP {createResponse.Status}.");
        }

        var bookingResult = _page.Locator(
            ".status-note--ok.is-shown[role='status'], .status-note--err.is-shown[role='alert']");
        await bookingResult.WaitForAsync(
            new() { State = WaitForSelectorState.Visible });
    }

    public async Task SubmitBookingAsync(
        string hotelId, string roomTypeId, DateTime checkIn, DateTime checkOut,
        string firstName, string lastName, string email)
    {
        await StartBookingAsync(hotelId, roomTypeId, checkIn, checkOut);
        await SubmitGuestAsync(firstName, lastName, email);
    }
}
