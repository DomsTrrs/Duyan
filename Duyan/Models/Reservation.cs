namespace Duyan.Models
{
    public class Reservation
    {
       public required int reservation_id { get; set; }
    
        public required int guest_id { get; set; }

        public required int room_id { get; set; }

        public required DateTime check_in_date { get; set; }

        public required DateTime check_out_date { get; set; }

        public required int number_of_guests { get; set; }

        public required decimal total_cost { get; set; }

        public required string status { get; set; }

        public required DateTime actual_check_in { get; set; }

        public required DateTime actual_check_out { get; set; }

        public required DateTime created_at { get; set; }


    }
}
