using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Tests;

[TestFixture]
[Order(2)]
[NonParallelizable]
public sealed class HotelManagementTests : BaseTest
{
    [Test, Order(1)]
    public async Task TC_PA_02_CreateHotelRecord()
    {
        await LoginAsAdminAsync();
        var name = $"Test Hotel {RunId}";
        await new AdminPage(Page).RegisterHotelAsync(name, "100 Test Street", "Test City", "09170000001", $"hotel{RunId}@example.test");
        Assert.That(await Page.Locator("body").InnerTextAsync(), Does.Contain(name));
    }

    [Test, Order(2)]
    public async Task TC_PA_04_AssignHotelManagerToHotel()
    {
        await LoginAsAdminAsync();
        var admin = new AdminPage(Page);
        var suffix = RunId;
        var hotelName = $"Assign Test Hotel {suffix}";
        var managerName = $"Assign Manager{suffix}";
        var managerUsername = $"assign{suffix}";
        await admin.RegisterHotelAsync(hotelName, "300 Test Street", "Test City", "09170000003", $"assign{suffix}@example.test");
        await admin.RegisterManagerAsync("Assign", $"Manager{suffix}", managerUsername, $"assignmanager{suffix}@example.test", hotelName, "TestPassword123!");
        await admin.OpenHotelsAsync();
        var row = Page.Locator("tr").Filter(new() { HasText = hotelName });
        var target = await row.Locator("button[title='Edit']").GetAttributeAsync("data-bs-target");
        await row.Locator("button[title='Edit']").ClickAsync();
        var modal = Page.Locator(target!);
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        var managerOption = modal.Locator("[name='User_id'] option")
            .Filter(new() { HasText = $"({managerUsername})" });
        var managerId = await managerOption.GetAttributeAsync("value");
        Assert.That(managerId, Is.Not.Null, "The newly registered manager must be available for assignment.");
        var managerSelect = modal.Locator("[name='User_id']");
        await managerSelect.SelectOptionAsync(managerId!);
        Assert.That(await managerSelect.InputValueAsync(), Is.EqualTo(managerId));
        var saveResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST" && response.Url.Contains("/Hotel/Edit", StringComparison.OrdinalIgnoreCase));
        await modal.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        var response = await saveResponse;
        if (response.Status >= 400)
        {
            var body = await Page.Locator("body").InnerTextAsync();
            throw new InvalidOperationException(
                $"Hotel manager assignment returned HTTP {response.Status}: {body[..Math.Min(body.Length, 2000)]}");
        }
        await admin.OpenHotelsAsync();
        Assert.That(await Page.Locator("body").InnerTextAsync(), Does.Contain(managerName));
    }

    [Test, Order(3)]
    public async Task TC_HM_02_SuspendRegisteredHotel()
    {
        await LoginAsAdminAsync();
        var admin = new AdminPage(Page);
        var hotelName = $"Suspend Test Hotel {RunId}";
        await admin.RegisterHotelAsync(hotelName, "400 Test Street", "Test City", "09170000004", $"suspend{RunId}@example.test");
        await admin.OpenHotelsAsync();
        var row = Page.Locator("tr").Filter(new() { HasText = hotelName });
        var target = await row.Locator("button[title='Edit']").GetAttributeAsync("data-bs-target");
        await row.Locator("button[title='Edit']").ClickAsync();
        var modal = Page.Locator(target!);
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await modal.Locator("[name='Status']").SelectOptionAsync(new SelectOptionValue { Label = "Suspended" });
        var saveResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST" && response.Url.Contains("/Hotel/Edit", StringComparison.OrdinalIgnoreCase));
        await modal.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        var response = await saveResponse;
        if (response.Status >= 400)
        {
            var body = await Page.Locator("body").InnerTextAsync();
            throw new InvalidOperationException(
                $"Hotel status edit returned HTTP {response.Status}: {body[..Math.Min(body.Length, 2000)]}");
        }
        await admin.OpenHotelsAsync();
        var updatedRow = Page.Locator("tr").Filter(new() { HasText = hotelName });
        Assert.That(await updatedRow.InnerTextAsync(), Does.Contain("Suspended"));
    }

    [Test, Order(4)]
    public async Task TC_HM_03_DeleteHotel()
    {
        await LoginAsAdminAsync();
        var name = $"Delete Test Hotel {RunId}";
        var admin = new AdminPage(Page);
        await admin.RegisterHotelAsync(name, "200 Test Street", "Test City", "09170000002", $"delete{RunId}@example.test");
        await admin.DeleteHotelAsync(name);
        Assert.That(await Page.Locator("tr").Filter(new() { HasText = name }).CountAsync(), Is.EqualTo(0));
    }
}
