namespace Duyan.Models
{
    // Canonical role labels stored on newly created accounts and in session.
    public static class Roles
    {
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
