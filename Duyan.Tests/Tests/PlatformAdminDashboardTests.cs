using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Tests;

[TestFixture]
[Order(1)]
[NonParallelizable]
public sealed class PlatformAdminDashboardTests : BaseTest
{
    [Test, Order(1)]
    public async Task TC_PA_01_ViewPlatformDashboard()
    {
        await LoginAsAdminAsync();
        Assert.That(Page.Url, Does.Contain("/PlatformAdmin/Dashboard"));
        Assert.That(await Page.GetByRole(AriaRole.Heading, new() { Name = "Platform Dashboard" }).IsVisibleAsync(), Is.True);
        Assert.That(await Page.GetByText("Registered hotels").IsVisibleAsync(), Is.True);
    }

    [Test, Order(2)]
    public async Task TC_PA_03_CreateHotelManagerAccount()
    {
        await LoginAsAdminAsync();
        var username = $"manager{RunId}";
        var email = $"manager{RunId}@example.test";
        await new AdminPage(Page).RegisterManagerAsync("Test", "Manager", username, email,
            TestSettings.Required("DUYAN_TEST_HOTEL_NAME"), "TestPassword123!");
        await new AdminPage(Page).OpenDashboardAsync();
        var emails = await Page.Locator(".acct-email").AllInnerTextsAsync();
        Assert.That(emails.Any(value => string.Equals(value.Trim(), email, StringComparison.OrdinalIgnoreCase)), Is.True);
    }

    [Test, Order(3)]
    public async Task TC_PA_05_EditHotelManagerAccount()
    {
        await LoginAsAdminAsync();
        var admin = new AdminPage(Page);
        var hotel = $"Edit Manager Hotel {RunId}";
        var firstName = $"Edit{RunId}";
        var lastName = $"TestManager{RunId}";
        var manager = $"{firstName} {lastName}";
        await admin.RegisterHotelAsync(hotel, "500 Test Street", "Test City", "09170000005", $"edit{RunId}@example.test");
        await admin.RegisterManagerAsync(firstName, lastName, $"editmanager{RunId}", $"editmanager{RunId}@example.test", hotel, "TestPassword123!");
        await admin.OpenDashboardAsync();
        var row = Page.Locator("tr").Filter(new() { HasText = manager });
        var target = await row.Locator("button[title='Edit']").GetAttributeAsync("data-bs-target");
        await row.Locator("button[title='Edit']").ClickAsync();
        var modal = Page.Locator(target!);
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await modal.Locator("[name='First_name']").FillAsync("Updated");
        await modal.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        var names = await Page.Locator(".acct-name").AllInnerTextsAsync();
        Assert.That(names.Any(value => value.StartsWith("Updated ", StringComparison.Ordinal)), Is.True);
    }
}
