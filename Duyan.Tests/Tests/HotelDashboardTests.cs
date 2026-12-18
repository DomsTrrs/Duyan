using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Tests;

[TestFixture]
[Order(7)]
[NonParallelizable]
public sealed class HotelDashboardTests : BaseTest
{
    [Test]
    public async Task TC_DASH_01_DisplayHotelDashboardStatistics()
    {
        await LoginAsManagerAndOpenDashboardAsync();

        var heading = Page.GetByRole(
            AriaRole.Heading,
            new() { Name = "Welcome, Manager!" });
        await heading.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Assert.That(await heading.IsVisibleAsync(), Is.True);

        var checkIns = Page.GetByText("Check-ins", new() { Exact = false }).First;
        await checkIns.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Assert.That(await checkIns.IsVisibleAsync(), Is.True);

        var checkOuts = Page.GetByText("Check-outs", new() { Exact = false }).First;
        await checkOuts.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Assert.That(await checkOuts.IsVisibleAsync(), Is.True);
    }
}
