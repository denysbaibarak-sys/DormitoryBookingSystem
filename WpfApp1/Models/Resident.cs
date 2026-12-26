
using System;

namespace WpfApp1.Models
{
    public class Resident
    {
        public int ResidentId { get; set; }

        public int StudentId { get; set; }

        // Бронювання необов'язкове
        public int? BookingId { get; set; }

        // Безпосередній зв'язок із кімнатою
        public int RoomId { get; set; }

        public DateTime CheckInDate { get; set; }

        public DateTime? CheckOutDate { get; set; }

        public string Status { get; set; } = "Living";

        public Student? Student { get; set; }

        public Booking? Booking { get; set; }

        public Room? Room { get; set; }
    }
}
