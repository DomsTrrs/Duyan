namespace Duyan.Models
{
    public class Payment
    {
        public required int payment_id { get; set; }

        public required int reservation_id { get; set; }

        public required decimal amount { get; set; }

        public required string payment_method { get; set; }

        public required DateTime payment_date { get; set; }

        public required string payment_status { get; set; }


    }
}
