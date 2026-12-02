namespace Duyan.Models
{
    public class Room
    {
    
            public required int room_id { get; set; }

        public required int hotel_id { get; set; }

        public required string room_type_id { get; set; }

        public required string room_number { get; set; }

        public required decimal rate { get; set; }

        public required string status { get; set; }


    }
}
