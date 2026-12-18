using Duyan.Tests.Utils;
using Microsoft.Playwright;
using System.Xml;
using static System.Net.Mime.MediaTypeNames;

namespace Duyan.Tests.Pages;

public sealed class AdminPage
{
    private readonly IPage _page;

    public AdminPage(IPage page) => _page = page;

    public async Task OpenDashboardAsync() =>
        await _page.GotoAsync($"{TestSettings.BaseUrl}/PlatformAdmin/Dashboard");

    public async Task OpenHotelsAsync() =>
        await _page.GotoAsync($"{TestSettings.BaseUrl}/PlatformAdmin/HotelManagement");

    public async Task RegisterHotelAsync(
        string name, string address, string city, string contact, string email)
    {
        await OpenHotelsAsync();
        await _page.GetByRole(AriaRole.Button, new() { Name = "Register Hotel" })
            .ClickAsync();

        var modal = _page.Locator("#registerHotelModal");
        await modal.Locator("#hotelName").FillAsync(name);
        await modal.Locator("#hotelAddress").FillAsync(address);
        await modal.Locator("#hotelCity").FillAsync(city);
        await modal.Locator("#hotelContact").FillAsync(contact);
        await modal.Locator("#hotelEmail").FillAsync(email);

        var createResponse = _page.WaitForResponseAsync(response =>
            response.Request.Method == "POST" && response.Url.Contains("/Hotel/Create", StringComparison.OrdinalIgnoreCase));
        await modal.GetByRole(
            AriaRole.Button,
            new() { Name = "Register hotel" }).ClickAsync();

        var response = await createResponse;
        if (response.Status >= 400)
            throw new InvalidOperationException($"Hotel registration returned HTTP {response.Status}.");

        await OpenHotelsAsync();
        var registered = _page.Locator("tr").Filter(new() { HasText = name });
        if (await registered.CountAsync() == 0)
        {
            var body = await _page.Locator("body").InnerTextAsync();
            throw new InvalidOperationException(
                $"Hotel '{name}' was not present after the create request. " +
                $"Page text: {body[..Math.Min(body.Length, 500)]}");
        }
    }

    public async Task RegisterManagerAsync(
        string firstName, string lastName, string username,
        string email, string hotelLabel, string password)
    {
        await OpenDashboardAsync();

        await _page.GetByRole(
            AriaRole.Button,
            new() { Name = "Register Hotel Manager" }).ClickAsync();

        var modal = _page.Locator("#registerHotelManagerModal");
        await modal.Locator("#adminReg_First_name").FillAsync(firstName);
        await modal.Locator("#adminReg_Last_name").FillAsync(lastName);
        await modal.Locator("#adminReg_Username").FillAsync(username);
        await modal.Locator("#adminReg_Email").FillAsync(email);
        await modal.Locator("#Hotel_id").SelectOptionAsync(
            new SelectOptionValue { Label = hotelLabel });
        await modal.Locator("#adminReg_Password").FillAsync(password);
        await modal.Locator("#adminReg_ConfirmPassword").FillAsync(password);

        var registerResponse = _page.WaitForResponseAsync(response =>
            response.Request.Method == "POST" && response.Url.Contains("/User/Create", StringComparison.OrdinalIgnoreCase));
        await modal.Locator("button[type='submit']").ClickAsync();
        var response = await registerResponse;
        if (response.Status >= 400)
            throw new InvalidOperationException($"Manager registration returned HTTP {response.Status}.");
        await OpenDashboardAsync();
        var registeredEmails = await _page.Locator(".acct-email").AllInnerTextsAsync();
        if (!registeredEmails.Any(value => string.Equals(
                value.Trim(), email, StringComparison.OrdinalIgnoreCase)))
        {
            var body = await _page.Locator("body").InnerTextAsync();
            throw new InvalidOperationException(
                $"Manager registration did not list '{email}'. " +
                $"Page text: {body[..Math.Min(body.Length, 500)]}");
        }
    }

    public async Task OpenHotelEditAsync(string hotelName)
    {
        var row = _page.Locator("tr").Filter(new() { HasText = hotelName });
        await row.GetByRole(AriaRole.Button, new() { Name = "Edit" }).ClickAsync();
    }

    public async Task EditHotelAsync(
        string hotelName, string newName, string newStatus)
    {
        await OpenHotelsAsync();
        await OpenHotelEditAsync(hotelName);

        var row = _page.Locator("tr").Filter(new() { HasText = hotelName });
        var target = await row.Locator("button[title='Edit']")
            .GetAttributeAsync("data-bs-target");
        var modal = _page.Locator(target!);

        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        await modal.Locator("[name='Hotel_name']").FillAsync(newName);
        await modal.Locator("[name='Status']").SelectOptionAsync(
            new SelectOptionValue { Label = newStatus });

        await modal.GetByRole(
            AriaRole.Button,
            new() { Name = "Save changes" }).ClickAsync();

        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    public async Task DeleteHotelAsync(string hotelName)
    {
        await OpenHotelsAsync();

        var row = _page.Locator("tr").Filter(new() { HasText = hotelName });
        var target = await row.Locator("button[title='Delete']")
            .GetAttributeAsync("data-bs-target");

        await row.Locator("button[title='Delete']").ClickAsync();

        await _page.Locator(target!).GetByRole(
            AriaRole.Button,
            new() { Name = "Yes, delete hotel" }).ClickAsync();

        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }
}
