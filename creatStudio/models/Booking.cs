namespace creatStudio.models
{
    public class Booking
    {
        public int Id { get; set; }
        public int StudioId { get; set; }
        public string StudioName { get; set; }

        public string ClientName { get; set; }
        public string ClientLogin { get; set; }
        public string ClientPhone { get; set; }
        public string Wishes { get; set; }

        public string Date { get; set; }
        public string Time { get; set; }

        public int Hours { get; set; }
        public double TotalPrice { get; set; }
    }
}
