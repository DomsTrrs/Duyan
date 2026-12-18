using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Tests;

[TestFixture]
[Order(4)]
[NonParallelizable]
public sealed class RoomManagementTests : BaseTest
{
    [Test]
    public async Task TC_RM_01_CreateRoomType()
    {
        await LoginAsManagerAsync();
        var name = $"Test Type {RunId}";
        await new RoomManagementPage(Page).AddRoomTypeAsync(name, "2500");
        Assert.That(await Page.Locator("body").InnerTextAsync(), Does.Contain(name));
    }

    [Test]
    public async Task TC_RM_02_RegisterRoom()
    {
        await LoginAsManagerAsync();
        var roomNumber = $"T{RunId[^6..]}";
        await new RoomManagementPage(Page).AddRoomAsync(roomNumber);
        Assert.That(await Page.Locator("body").InnerTextAsync(), Does.Contain(roomNumber));
    }

    [Test]
    public async Task TC_RM_03_UpdateRoomStatus()
    {
        await LoginAsManagerAsync();
        await new RoomManagementPage(Page).EditRoomStatusAsync(TestSettings.Required("DUYAN_TEST_ROOM_NUMBER"), "Cleaning");
        var roomText = await new RoomManagementPage(Page)
            .ReadRoomRowTextAsync(TestSettings.Required("DUYAN_TEST_ROOM_NUMBER"));
        Assert.That(roomText, Does.Contain("Cleaning"));
    }

    [Test]
    public async Task TC_RM_04_PreventDuplicateRoomNumber()
    {
        await LoginAsManagerAsync();
        await new RoomManagementPage(Page).AddRoomAsync(TestSettings.Required("DUYAN_TEST_ROOM_NUMBER"));
        Assert.That(await Page.GetByText("This room number already exists.").IsVisibleAsync(), Is.True);
    }
}
