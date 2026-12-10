namespace Duyan.Models
{
    public class Guest
    {

        public required int Guest_Id { get; set; }

        public required int hotel_id { get; set; }

        public required string first_name { get; set; }

        public required string last_name { get; set; }

        public required string email { get; set; }

        public required string contact_number { get; set; }

        public required string address { get; set; }

        public required DateTime created_at { get; set; }
    }
} 
