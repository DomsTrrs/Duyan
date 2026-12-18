namespace Duyan.Tests.Utils;

public static class TestSettings
{
    public static string BaseUrl =>
        Environment.GetEnvironmentVariable("DUYAN_TEST_BASE_URL")
        ?? "https://localhost:7250";

    public static string AdminUsername => Required("DUYAN_TEST_ADMIN_USERNAME");
    public static string AdminPassword => Required("DUYAN_TEST_ADMIN_PASSWORD");
    public static string ManagerUsername => Required("DUYAN_TEST_MANAGER_USERNAME");
    public static string ManagerPassword => Required("DUYAN_TEST_MANAGER_PASSWORD");

    // Seeded test data: hotel 1, room type 1 (Deluxe Double), and room type 8
    // (a valid room type with no rooms, for the unavailable-room scenario).
    public static string HotelId => Required("DUYAN_TEST_HOTEL_ID");
    public static string RoomTypeId => Required("DUYAN_TEST_ROOM_TYPE_ID");
    public static string UnavailableRoomTypeId =>
        Required("DUYAN_TEST_UNAVAILABLE_ROOM_TYPE_ID");
    public static string OverlapRoomTypeId =>
        Required("DUYAN_TEST_OVERLAP_ROOM_TYPE_ID");
    public static string FrontDeskRoomTypeId =>
        Required("DUYAN_TEST_FRONTDESK_ROOM_TYPE_ID");

    public static decimal RoomRate =>
        decimal.Parse(Required("DUYAN_TEST_ROOM_RATE"));

    public static string Required(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException(
                $"Set the {name} environment variable before running the UI tests.");

        return value;
    }
}
