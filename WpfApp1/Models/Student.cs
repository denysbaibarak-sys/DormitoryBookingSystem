
namespace WpfApp1.Models
{
    public class Student
    {
        public int StudentId { get; set; }
        public int UserId { get; set; }

        public string StudentCardNumber { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string Faculty { get; set; } = string.Empty;

        public User? User { get; set; }
    }
}
