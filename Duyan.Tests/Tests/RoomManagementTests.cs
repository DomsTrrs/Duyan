using Duyan.Models;
using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[TestFixture]
[NonParallelizable]
[Category("RoomManagement")]
public sealed class RoomManagementTests : HotelTestBase
{
    [Test]
    public async Task TC_RM_01_CreateRoomType()
    {
        await Login();
        Redirect(await Post("/RoomType/Create", ("type_name", "Temporary Type"), ("base_rate", "2500"),
            ("max_occupancy", "2"), ("description", "Test"), ("amenities", "Wi-Fi")), "/HotelManager/RoomManagement");
        var type = Read(db => db.RoomType.Single(t => t.hotel_id == 1 && t.type_name == "Temporary Type"));
        Assert.That(type.base_rate, Is.EqualTo(2500m));
        Assert.That(type.max_occupancy, Is.EqualTo(2));
        Assert.That(type.description, Is.EqualTo("Test"));
        Assert.That(type.amenities, Is.EqualTo("Wi-Fi"));
    }

    [Test]
    public async Task TC_RM_02_RegisterRoom()
    {
        await Login();
        Redirect(await Post("/Room/Create", ("room_number", "103"), ("room_type_id", "1"), ("room_status_id", "1")),
            "/HotelManager/RoomManagement");
        var room = Read(db => db.Room.Single(r => r.hotel_id == 1 && r.room_number == "103"));
        Assert.That(room.room_type_id, Is.EqualTo(1));
        Assert.That(room.room_status_id, Is.EqualTo(RoomStatusIds.Ready));
    }

    [Test]
    public async Task TC_RM_03_UpdateRoomStatus()
    {
        await Login();
        Redirect(await Post("/Room/Edit", ("room_id", "1"), ("room_number", "101"), ("room_type_id", "1"),
            ("room_status_id", "3")), "/HotelManager/RoomManagement");
        Assert.That(Read(db => db.Room.Single(r => r.room_id == 1).room_status_id), Is.EqualTo(RoomStatusIds.Cleaning));
    }

    [Test]
    public async Task TC_RM_04_PreventDuplicateRoomNumber()
    {
        await Login();
        Redirect(await Post("/Room/Create", ("room_number", "101"), ("room_type_id", "1"), ("room_status_id", "1")),
            "/HotelManager/RoomManagement");
        Assert.That(Read(db => db.Room.Count(r => r.hotel_id == 1 && r.room_number == "101")), Is.EqualTo(1));
        Assert.That(Read(db => db.Room.Count(r => r.hotel_id == 1)), Is.EqualTo(2));
    }
}
