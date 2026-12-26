
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WpfApp1.Models
{
    [Table("Applications")]
    public class DormitoryApplication
    {
        [Key]
        public int ApplicationId { get; set; }

        public int StudentId { get; set; }

        public int RoomId { get; set; }

        public DateTime DesiredStartDate { get; set; }

        public DateTime DesiredEndDate { get; set; }

        public DateTime ApplicationDate { get; set; }

        public string Status { get; set; } = "Pending";

        public string? Comment { get; set; }
    }
}
