using Duyan.Models;
using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[TestFixture]
[NonParallelizable]
[Category("PlatformAdmin")]
public sealed class PlatformAdminTests : HotelTestBase
{
    [Test]
    public async Task DeletingAssignedManagerKeepsHotelWithoutManager()
    {
        await Login(true);
        Redirect(await EditHotel("Active", "2"), "/PlatformAdmin/HotelManagement");
        Assert.That(Read(db => db.Hotel.Single(h => h.Hotel_id == 1).User_id), Is.EqualTo(2));

        Redirect(await Post("/User/Delete", ("id", "2")), "/PlatformAdmin");
        Assert.That(Read(db => db.User.Any(u => u.User_id == 2)), Is.False);
        Assert.That(Read(db => db.Hotel.Single(h => h.Hotel_id == 1).User_id), Is.Null);
    }

    [Test]
    public async Task TC_PA_01_ViewPlatformDashboard()
    {
        await Login(true);
        var html = await _client.GetStringAsync("/PlatformAdmin/Dashboard");
        Assert.That(html, Does.Contain("Platform Dashboard").And.Contain("Suite Hotel"));
        AssertStat(html, "Registered hotels", "1");
        AssertStat(html, "Active hotels", "1");
        AssertStat(html, "Hotel Managers", "1");
    }

    [Test]
    public async Task TC_PA_03_CreateHotelManagerAccount()
    {
        await Login(true);
        Redirect(await Post("/User/Create", ("First_name", "New"), ("Last_name", "Manager"), ("Username", "newmanager"),
            ("Email", "newmanager@example.test"), ("Hotel_id", "1"), ("Role", Roles.HotelManager),
            ("Password", SuiteHost.Password), ("ConfirmPassword", SuiteHost.Password)), "/PlatformAdmin");
        var user = Read(db => db.User.Single(u => u.Username == "newmanager"));
        Assert.That(user.role_id, Is.EqualTo(Roles.HotelManagerId));
        Assert.That(user.Hotel_id, Is.EqualTo(1));
        Assert.That(user.Email, Is.EqualTo("newmanager@example.test"));
    }

    [Test]
    public async Task TC_PA_04_AssignHotelManagerToHotel()
    {
        // The application supports assignment, without a registration-request rejection workflow.
        await Login(true);
        Redirect(await EditHotel("Active", "2"), "/PlatformAdmin/HotelManagement");
        Assert.That(Read(db => db.Hotel.Single(h => h.Hotel_id == 1).User_id), Is.EqualTo(2));
        Assert.That(Read(db => db.User.Single(u => u.User_id == 2).Hotel_id), Is.EqualTo(1));
    }

    [Test]
    public async Task TC_PA_05_EditHotelManagerAccount()
    {
        await Login(true);
        Redirect(await Post("/User/Edit", ("User_id", "2"), ("Hotel_id", "1"), ("First_name", "Updated"),
            ("Last_name", "Manager"), ("Username", "manager"), ("Email", "updated@example.test"),
            ("role", Roles.HotelManager), ("is_active", "true")), "/PlatformAdmin");
        var user = Read(db => db.User.Single(u => u.User_id == 2));
        Assert.That(user.First_name, Is.EqualTo("Updated"));
        Assert.That(user.Email, Is.EqualTo("updated@example.test"));
        Assert.That(user.Hotel_id, Is.EqualTo(1));
        Assert.That(user.role_id, Is.EqualTo(Roles.HotelManagerId));
    }
}
