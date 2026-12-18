using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[TestFixture]
[NonParallelizable]
[Category("HotelInformation")]
public sealed class HotelInformationTests : HotelTestBase
{
    [Test]
    public async Task TC_HM_01_UpdateHotelInformation()
    {
        await Login();
        var response = await Post("/Hotel/Edit", ("Hotel_id", "1"), ("Hotel_name", "Updated Suite"),
            ("Address", "2 Test Street"), ("City", "Test City"), ("Contact_number", "09179990000"),
            ("Hotel_Email", "updated@example.test"), ("Check_in_time", "15:00:00"),
            ("Check_out_time", "11:00:00"), ("Status", "Active"), ("User_id", "2"));
        Redirect(response, "/HotelManager/RoomManagement");
        var hotel = Read(db => db.Hotel.Single());
        Assert.That(hotel.Hotel_name, Is.EqualTo("Updated Suite"));
        Assert.That(hotel.Address, Is.EqualTo("2 Test Street"));
        Assert.That(hotel.Contact_number, Is.EqualTo("09179990000"));
        Assert.That(hotel.email, Is.EqualTo("updated@example.test"));
        Assert.That(hotel.Check_in_time, Is.EqualTo(TimeSpan.FromHours(15)));
    }
}
