
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WpfApp1.Data;
using WpfApp1.Models;

namespace WpfApp1.Services
{

    public class StudentService
    {
        public class StudentBookingRow
        {
            public int BookingId { get; set; }
            public string DormitoryName { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string RoomNumber { get; set; } = string.Empty;
            public int Floor { get; set; }
            public string RoomType { get; set; } = string.Empty;
            public decimal MonthlyPrice { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public DateTime BookingDate { get; set; }
            public string Status { get; set; } = string.Empty;
            public string ResidentStatus { get; set; } = string.Empty;

            public string StatusDisplay => Status switch
            {
                "Active" => "Активне",
                "Completed" => "Завершене",
                "Cancelled" => "Скасоване",
                _ => Status
            };
        }

        public class StudentApplicationRow
        {
            public int ApplicationId { get; set; }
            public string DormitoryName { get; set; } = string.Empty;
            public string RoomNumber { get; set; } = string.Empty;
            public DateTime ApplicationDate { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public string Status { get; set; } = string.Empty;
        }
        public async Task<List<StudentApplicationRow>> GetStudentApplicationsAsync(int userId)
        {
            await using var db = new ApplicationDbContext();

            var student = await db.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null)
                return new List<StudentApplicationRow>();

            var applications =
                from a in db.Applications.AsNoTracking()
                join r in db.Rooms on a.RoomId equals r.RoomId
                join d in db.Dormitories on r.DormitoryId equals d.DormitoryId
                where a.StudentId == student.StudentId
                orderby a.ApplicationDate descending
                select new StudentApplicationRow
                {
                    ApplicationId = a.ApplicationId,
                    DormitoryName = d.Name,
                    RoomNumber = r.RoomNumber,
                    ApplicationDate = a.ApplicationDate,
                    StartDate = a.DesiredStartDate,
                    EndDate = a.DesiredEndDate,
                    Status = a.Status
                };

            return await applications.ToListAsync();
        }

        public async Task<List<StudentBookingRow>> GetStudentBookingsAsync(int userId)
        {
            await using var db = new ApplicationDbContext();

            var student = await db.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null)
                return new List<StudentBookingRow>();

            var bookings = await (
                from a in db.Applications.AsNoTracking()
                join b in db.Bookings.AsNoTracking()
                    on a.ApplicationId equals b.ApplicationId
                join r in db.Rooms.AsNoTracking()
                    on b.RoomId equals r.RoomId
                join d in db.Dormitories.AsNoTracking()
                    on r.DormitoryId equals d.DormitoryId
                where a.StudentId == student.StudentId
                orderby b.BookingDate descending
                select new StudentBookingRow
                {
                    BookingId = b.BookingId,
                    DormitoryName = d.Name,
                    Address = d.Address,
                    RoomNumber = r.RoomNumber,
                    Floor = r.Floor,
                    RoomType = r.RoomType,
                    MonthlyPrice = r.MonthlyPrice,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    BookingDate = b.BookingDate,
                    Status = b.Status
                }
            ).ToListAsync();

            if (bookings.Count == 0)
                return bookings;

            var bookingIds = bookings
                .Select(b => b.BookingId)
                .ToList();

            var residents = await db.Residents
                .AsNoTracking()
                .Where(r =>
                    r.StudentId == student.StudentId &&
                    r.BookingId.HasValue &&
                    bookingIds.Contains(r.BookingId.Value))
                .ToListAsync();

            foreach (var booking in bookings)
            {
                var resident = residents.FirstOrDefault(
                    r => r.BookingId == booking.BookingId);

                if (resident == null)
                {
                    booking.ResidentStatus = "Ще не заселено";
                }
                else if (resident.Status == "Living")
                {
                    booking.ResidentStatus = "Студент заселений";
                }
                else
                {
                    booking.ResidentStatus = resident.Status;
                }
            }

            return bookings;
        }

        public async Task<(bool Success, string Message)> SubmitApplicationAsync(
            int userId,
            int roomId,
            DateTime startDate,
            DateTime endDate)
        {
            if (startDate.Date < DateTime.Today)
            {
                return (false, "Дата заселення не може бути в минулому.");
            }

            if (endDate.Date <= startDate.Date)
            {
                return (false, "Дата виселення повинна бути пізніше дати заселення.");
            }

            await using var db = new ApplicationDbContext();

            var student = await db.Students
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null)
            {
                return (
                    false,
                    "Профіль студента не знайдено. Заповніть дані студента у профілі.");
            }

            var room = await db.Rooms
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.RoomId == roomId);

            if (room == null)
            {
                return (false, "Кімнату не знайдено.");
            }

            bool hasPendingApplication = await db.Applications.AnyAsync(a =>
    a.StudentId == student.StudentId &&
    a.Status == "Pending" &&
    a.DesiredStartDate < endDate.Date &&
    a.DesiredEndDate > startDate.Date);

            if (hasPendingApplication)
            {
                return (
                    false,
                    "У вас уже є заявка на цей період, яка очікує розгляду.");
            }

            bool hasActiveBooking = await (
                from a in db.Applications
                join b in db.Bookings
                    on a.ApplicationId equals b.ApplicationId
                where a.StudentId == student.StudentId
                      && b.Status == "Active"
                      && b.StartDate < endDate.Date
                      && b.EndDate > startDate.Date
                select b
            ).AnyAsync();

            if (hasActiveBooking)
            {
                return (
                    false,
                    "На цей період у вас уже є активне бронювання.");
            }

            int occupiedPlaces = await db.Residents.CountAsync(r =>
                r.RoomId == roomId &&
                r.Status == "Living" &&
                r.CheckInDate < endDate.Date &&
                (r.CheckOutDate == null || r.CheckOutDate > startDate.Date));

            if (occupiedPlaces >= room.Capacity)
            {
                return (
                    false,
                    "На вибраний період у кімнаті немає вільних місць.");
            }

            var application = new DormitoryApplication
            {
                StudentId = student.StudentId,
                RoomId = roomId,
                DesiredStartDate = startDate.Date,
                DesiredEndDate = endDate.Date,
                ApplicationDate = DateTime.Now,
                Status = "Pending",
                Comment = null
            };

            db.Applications.Add(application);

            await db.SaveChangesAsync();

            return (
                true,
                "Заявку успішно надіслано. Очікуйте на розгляд працівником гуртожитку.");
        }

        public async Task<List<DormitoryCatalogItem>> GetDormitoriesAsync()
        {
            await using var db = new ApplicationDbContext();

            var today = DateTime.Today;

            var dormitories = await db.Dormitories
                .AsNoTracking()
                .Include(d => d.Rooms)
                .OrderBy(d => d.Name)
                .ToListAsync();

            var occupiedRooms = await db.Residents
                .AsNoTracking()
                .Where(r =>
                    r.Status == "Living" &&
                    r.CheckInDate <= today &&
                    r.CheckOutDate == null)
                .GroupBy(r => r.RoomId)
                .Select(g => new
                {
                    RoomId = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(x => x.RoomId, x => x.Count);

            var result = new List<DormitoryCatalogItem>();

            foreach (var dormitory in dormitories)
            {
                var rooms = dormitory.Rooms.Select(room =>
                {
                    int occupied = occupiedRooms.TryGetValue(
                        room.RoomId, out int count) ? count : 0;

                    int free = Math.Max(0, room.Capacity - occupied);

                    return new RoomCatalogItem
                    {
                        RoomId = room.RoomId,
                        DormitoryId = dormitory.DormitoryId,
                        DormitoryName = dormitory.Name,
                        DormitoryAddress = dormitory.Address,
                        RoomNumber = room.RoomNumber,
                        Floor = room.Floor,
                        RoomType = room.RoomType,
                        Capacity = room.Capacity,
                        OccupiedPlaces = occupied,
                        FreePlaces = free,
                        MonthlyPrice = room.MonthlyPrice,
                        Description = room.Description,
                        ImagePath = room.ImagePath
                    };
                }).ToList();

                result.Add(new DormitoryCatalogItem
                {
                    DormitoryId = dormitory.DormitoryId,
                    Name = dormitory.Name,
                    Address = dormitory.Address,
                    Description = dormitory.Description,
                    TotalFloors = dormitory.TotalFloors,
                    ImagePath = dormitory.ImagePath,
                    TotalRooms = rooms.Count,
                    TotalPlaces = rooms.Sum(r => r.Capacity),
                    AvailableRooms = rooms
                        .Where(r => r.FreePlaces > 0)
                        .ToList()
                });
            }

            return result;
        }
    }

    public class DormitoryCatalogItem
    {
        public int DormitoryId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int TotalFloors { get; set; }

        public string? ImagePath { get; set; }

        public int TotalRooms { get; set; }

        public int TotalPlaces { get; set; }

        public List<RoomCatalogItem> AvailableRooms { get; set; } = new();
    }

    public class RoomCatalogItem
    {
        public int RoomId { get; set; }

        public int DormitoryId { get; set; }

        public string DormitoryName { get; set; } = string.Empty;

        public string DormitoryAddress { get; set; } = string.Empty;

        public string RoomNumber { get; set; } = string.Empty;

        public int Floor { get; set; }

        public string RoomType { get; set; } = string.Empty;

        public int Capacity { get; set; }

        public int OccupiedPlaces { get; set; }

        public int FreePlaces { get; set; }

        public decimal MonthlyPrice { get; set; }

        public string? Description { get; set; }

        public string? ImagePath { get; set; }
    }
}
