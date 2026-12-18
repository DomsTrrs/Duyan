using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[TestFixture]
[NonParallelizable]
[Category("HotelDashboard")]
public sealed class HotelDashboardTests : HotelTestBase
{
    [Test]
    public async Task TC_DASH_01_DisplayHotelDashboardStatistics()
    {
        await Login();
        var html = await _client.GetStringAsync("/HotelManager/Dashboard");
        Assert.That(html, Does.Contain("Welcome, Manager!").And.Contain("0 / 2 Rooms"));
        AssertStat(html, "Occupancy Rate", "0%");
        AssertStat(html, "Arrivals", "1");
        AssertStat(html, "Departures", "0");
        AssertStat(html, "Check-ins", "0");
        AssertStat(html, "Check-outs", "0");
        Assert.That(html, Does.Contain("₱0.00"));
        await CheckIn();
        html = await _client.GetStringAsync("/HotelManager/Dashboard");
        AssertStat(html, "Occupancy Rate", "50%");
        AssertStat(html, "Check-ins", "1");
        await CheckOut();
        html = await _client.GetStringAsync("/HotelManager/Dashboard");
        AssertStat(html, "Check-outs", "1");
        Assert.That(html, Does.Contain("₱10,000.00"));
    }
}

