namespace WpfApp1.Models
{
    public class Room
    {
        public int RoomId { get; set; }

        public int DormitoryId { get; set; }

        public string RoomNumber { get; set; } = string.Empty;

        public int Floor { get; set; }

        public int Capacity { get; set; }

        public string RoomType { get; set; } = string.Empty;

        public decimal MonthlyPrice { get; set; }

        public string? Description { get; set; }
        public string? ImagePath { get; set; }
        public Dormitory? Dormitory { get; set; }
    }
}