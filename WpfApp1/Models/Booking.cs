using System;

namespace WpfApp1.Models
{
    public class Booking
    {
        public int BookingId { get; set; }

        public int ApplicationId { get; set; }

        public int RoomId { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public DateTime BookingDate { get; set; }

        public string Status { get; set; } = "Active";
    }
}