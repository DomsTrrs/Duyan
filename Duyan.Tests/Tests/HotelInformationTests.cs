using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Tests;

[TestFixture]
[Order(3)]
[NonParallelizable]
public sealed class HotelInformationTests : BaseTest
{
    [Test]
    public async Task TC_HM_01_UpdateHotelInformation()
    {
        await LoginAsManagerAsync();
        await new RoomManagementPage(Page).OpenAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Edit Hotel" }).ClickAsync();
        var modal = Page.Locator("[id^='editHotelModal-']").First;
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await modal.Locator("[name='Contact_number']").FillAsync("09179990000");
        await modal.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        Assert.That(Page.Url, Does.Contain("RoomManagement"));
    }
}
