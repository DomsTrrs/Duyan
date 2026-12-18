using Duyan.Models;
using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[TestFixture]
[NonParallelizable]
[Category("HotelManagement")]
public sealed class HotelManagementTests : HotelTestBase
{
    [Test]
    public async Task TC_PA_02_CreateHotelRecord()
    {
        // The application registers hotels directly; the case title describes this workflow.
        await Login(true);
        Redirect(await CreateHotel("Temporary Hotel"), "/PlatformAdmin/HotelManagement");
        var hotel = Read(db => db.Hotel.Single(h => h.Hotel_name == "Temporary Hotel"));
        Assert.That(hotel.Address, Is.EqualTo("1 Test Street"));
        Assert.That(hotel.email, Is.EqualTo("new@example.test"));
        Assert.That(hotel.Status, Is.EqualTo(HotelStatus.Active));
    }

    [Test]
    public async Task TC_HM_02_SuspendRegisteredHotel()
    {
        await Login(true);
        Redirect(await EditHotel("Suspended", "2"), "/PlatformAdmin/HotelManagement");
        Assert.That(Read(db => db.Hotel.Single().Status), Is.EqualTo(HotelStatus.Suspended));
    }

    [Test]
    public async Task TC_HM_03_DeleteHotel()
    {
        await Login(true);
        await CreateHotel("Temporary Hotel");
        var id = Read(db => db.Hotel.Single(h => h.Hotel_name == "Temporary Hotel").Hotel_id);
        Redirect(await Post("/Hotel/Delete", ("Hotel_id", id.ToString())), "/PlatformAdmin/HotelManagement");
        Assert.That(Read(db => db.Hotel.Count(h => h.Hotel_id == id)), Is.Zero);
        Assert.That(Read(db => db.Hotel.Count(h => h.Hotel_id == 1)), Is.EqualTo(1));
    }
}
