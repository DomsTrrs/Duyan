using Duyan.Tests.Utils;
using Microsoft.Playwright;
using System.Xml;
using static System.Net.Mime.MediaTypeNames;

namespace Duyan.Tests.Pages;

public sealed class ReservationManagementPage
{
    private readonly IPage _page;

    public ReservationManagementPage(IPage page) => _page = page;

    public async Task OpenAsync() =>
        await _page.GotoAsync(
            $"{TestSettings.BaseUrl}/HotelManager/ReservationManagement");

    public async Task AddWalkInAsync(
        string firstName, string lastName, string email,
        string roomTypeValue, DateTime checkIn, DateTime checkOut)
    {
        await OpenAsync();
        await _page.GetByRole(AriaRole.Button, new() { Name = "Add Reservation" })
            .ClickAsync();

        var modal = _page.Locator("#addReservationModal");
        await modal.Locator("#resFirstName").FillAsync(firstName);
        await modal.Locator("#resLastName").FillAsync(lastName);
        await modal.Locator("#resContact").FillAsync("09171234567");
        await modal.Locator("#resEmail").FillAsync(email);
        await modal.Locator("#resAddress").FillAsync("Test address");
        await modal.Locator("#resRoomType").SelectOptionAsync(roomTypeValue);
        await modal.Locator("#resCheckIn").FillAsync(checkIn.ToString("yyyy-MM-dd"));
        await modal.Locator("#resCheckOut").FillAsync(checkOut.ToString("yyyy-MM-dd"));

        await modal.GetByRole(
            AriaRole.Button,
            new() { Name = "Save Reservation" }).ClickAsync();

        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        var notice = _page.Locator(".duyan-toast__msg");
        if (await notice.CountAsync() > 0)
        {
            var message = await notice.First.InnerTextAsync();
            if (!message.Contains("Walk-in reservation added", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Walk-in reservation was rejected: {message}");
        }
    }

    public async Task UpdateGuestAsync(
        string guestName, string newFirstName, string newEmail)
    {
        await OpenAsync();

        var row = (await FindRowByGuestNameAsync(guestName))!;

        var target = await row.Locator("button[title='Edit']")
            .GetAttributeAsync("data-bs-target");

        await row.Locator("button[title='Edit']").ClickAsync();

        var modal = _page.Locator(target!);
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await modal.Locator("[name='first_name']").FillAsync(newFirstName);
        await modal.Locator("[name='email']").FillAsync(newEmail);

        await modal.GetByRole(
            AriaRole.Button,
            new() { Name = "Save Changes" }).ClickAsync();

        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        await OpenAsync();
    }

    public async Task<string> ReadReservationRowAsync(string guestName)
    {
        await OpenAsync();
        return await (await FindRowByGuestNameAsync(guestName))!.InnerTextAsync();
    }

    public async Task<string> ReadRoomNumberAsync(string guestName)
    {
        await OpenAsync();
        var row = (await FindRowByGuestNameAsync(guestName))!;
        var roomAndType = await row.Locator("td").Nth(1).InnerTextAsync();
        var roomNumber = roomAndType.Split('·', 2)[0].Trim();
        return roomNumber;
    }

    public async Task<string> ReadReservationIdAsync(string guestName)
    {
        await OpenAsync();
        var row = (await FindRowByGuestNameAsync(guestName))!;
        var target = await row.Locator("button[title='Cancel']")
            .GetAttributeAsync("data-bs-target");
        var match = System.Text.RegularExpressions.Regex.Match(target ?? "", @"\d+$");
        if (!match.Success)
            throw new InvalidOperationException($"Could not read reservation ID for {guestName}.");
        return match.Value;
    }

    public async Task CancelReservationAsync(string guestName)
    {
        await OpenAsync();

        var row = await FindRowByGuestNameAsync(guestName, required: false);
        if (row == null)
            return;

        var target = await row.Locator("button[title='Cancel']")
            .GetAttributeAsync("data-bs-target");

        await row.Locator("button[title='Cancel']").ClickAsync();

        await _page.Locator(target!).Locator("button[type='submit']").ClickAsync();

        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    private async Task<ILocator?> FindRowByGuestNameAsync(
        string guestName, bool required = true)
    {
        var rows = _page.Locator(".resv-row");
        for (var index = 0; index < await rows.CountAsync(); index++)
        {
            var row = rows.Nth(index);
            var name = (await row.Locator(".resv-name").InnerTextAsync()).Trim();
            if (name.Contains(guestName, StringComparison.OrdinalIgnoreCase))
                return row;
        }

        if (!required)
            return null;

        throw new InvalidOperationException(
            $"Reservation row for guest '{guestName}' was not found.");
    }
}
