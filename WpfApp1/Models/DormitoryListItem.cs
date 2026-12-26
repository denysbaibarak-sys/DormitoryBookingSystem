using System.Windows.Media.Imaging;

namespace WpfApp1.Models
{
    public class DormitoryListItem
    {
        public int DormitoryId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public int TotalFloors { get; set; }

        public int RoomCount { get; set; }

        public int TotalCapacity { get; set; }

        public string? ImagePath { get; set; }

        public BitmapImage? Image { get; set; }
    }
}