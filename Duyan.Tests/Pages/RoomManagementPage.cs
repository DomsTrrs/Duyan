using Duyan.Tests.Utils;
using Microsoft.Playwright;
using System.Xml;
using static System.Net.Mime.MediaTypeNames;

namespace Duyan.Tests.Pages;

public sealed class RoomManagementPage
{
    private readonly IPage _page;

    public RoomManagementPage(IPage page) => _page = page;

    public async Task OpenAsync() =>
        await _page.GotoAsync($"{TestSettings.BaseUrl}/HotelManager/RoomManagement");

    public async Task AddRoomTypeAsync(
        string name, string rate, string occupancy = "2")
    {
        await OpenAsync();
        await _page.Locator("#typeName").FillAsync(name);
        await _page.Locator("#typeRate").FillAsync(rate);
        await _page.Locator("#typeOccupancy").FillAsync(occupancy);
        await _page.Locator("#typeAmenities").FillAsync("Wi-Fi");
        await _page.Locator("#typeDescription").FillAsync("Automated test room type");

        await _page.Locator("form[action*='/RoomType/Create'] button[type='submit']")
            .ClickAsync();

        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    public async Task AddRoomAsync(string roomNumber, string? roomTypeValue = null)
    {
        await OpenAsync();

        if (roomTypeValue == null)
            await _page.Locator("#roomTypeId").SelectOptionAsync(
                new SelectOptionValue { Index = 1 });
        else
            await _page.Locator("#roomTypeId").SelectOptionAsync(roomTypeValue);

        await _page.Locator("#roomNumber").FillAsync(roomNumber);

        await _page.Locator("form[action*='/Room/Create'] button[type='submit']")
            .ClickAsync();

        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    public async Task EditRoomStatusAsync(string roomNumber, string statusLabel)
    {
        await OpenAsync();

        var roomLabels = _page.Locator(".rm-room-no");
        ILocator? row = null;
        for (var index = 0; index < await roomLabels.CountAsync(); index++)
        {
            var label = roomLabels.Nth(index);
            if (string.Equals(
                (await label.InnerTextAsync()).Trim(),
                roomNumber,
                StringComparison.OrdinalIgnoreCase))
            {
                row = label.Locator("xpath=..");
                break;
            }
        }

        var targetRow = row ?? throw new InvalidOperationException(
            $"Room {roomNumber} was not found in room management.");

        var target = await targetRow.Locator("button[title='Edit']")
            .GetAttributeAsync("data-bs-target");
        await targetRow.Locator("button[title='Edit']").ClickAsync();

        var modal = _page.Locator(target!);
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await modal.Locator("[name='room_status_id'], [name='status']")
            .SelectOptionAsync(new SelectOptionValue { Label = statusLabel });

        await modal.GetByRole(AriaRole.Button, new() { Name = "Save changes" })
            .ClickAsync();

        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    public async Task<string> ReadRoomRowTextAsync(string roomNumber)
    {
        await OpenAsync();
        var labels = _page.Locator(".rm-room-no");
        for (var index = 0; index < await labels.CountAsync(); index++)
        {
            var label = labels.Nth(index);
            if (string.Equals((await label.InnerTextAsync()).Trim(), roomNumber,
                    StringComparison.OrdinalIgnoreCase))
                return await label.Locator("xpath=..").InnerTextAsync();
        }

        throw new InvalidOperationException($"Room {roomNumber} was not found in room management.");
    }
}
