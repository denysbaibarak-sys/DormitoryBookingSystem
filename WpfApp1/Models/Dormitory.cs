using System.Collections.Generic;

namespace WpfApp1.Models
{
    public class Dormitory
    {
        public int DormitoryId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int TotalFloors { get; set; }

        public string? Phone { get; set; }
        public string? ImagePath { get; set; }
        public ICollection<Room> Rooms { get; set; }
            = new List<Room>();
    }
}