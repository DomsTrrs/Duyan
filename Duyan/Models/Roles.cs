namespace Duyan.Models
{
    // Canonical labels and keys for the Roles lookup table and session values.
    public static class Roles
    {
        public const int PlatformAdminId = 1;
        public const int HotelManagerId = 2;
        public const int HotelStaffId = 3;

        public const string PlatformAdmin = "Platform Admin";
        public const string HotelManager = "Hotel Manager";
        public const string HotelStaff = "Hotel Staff";

        public static string? Normalize(string? role) => role?.Trim().ToLowerInvariant() switch
        {
            "platform admin" or "platformadmin" => PlatformAdmin,
            "hotel manager" or "hoteladmin" => HotelManager,
            "hotel staff" or "hotelstaff" => HotelStaff,
            _ => null
        };
    }
}
