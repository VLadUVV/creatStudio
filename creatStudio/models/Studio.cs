using System.Linq;

namespace creatStudio.models
{
    public class Studio
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string Description { get; set; }
        public double PricePerHour { get; set; }

        public string PhotoPath { get; set; }

        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public string MainPhoto
        {
            get
            {
                if (string.IsNullOrEmpty(PhotoPath)) return "/images/placeholder.png"; // Заглушка если нет фото
                return PhotoPath.Split(';').FirstOrDefault();
            }
        }
    }
}