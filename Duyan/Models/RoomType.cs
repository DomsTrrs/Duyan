namespace Duyan.Models
{
    public class RoomType
    {

        public required int room_type_id { get; set; }
        public required int hotel_id { get; set; }
        public required string type_name { get; set; }
        public required string description { get; set; }
        public required decimal base_rate { get; set; }
        public required int max_occupancy { get; set; }
        public required string amenities { get; set; }
    }
}
