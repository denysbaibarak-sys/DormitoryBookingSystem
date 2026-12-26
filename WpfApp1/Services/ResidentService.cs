
using Microsoft.EntityFrameworkCore;
using System;
using System.Data;
using System.Threading.Tasks;
using WpfApp1.Data;
using WpfApp1.Models;

namespace WpfApp1.Services
{
    public class ResidentService
    {
        public async Task<(bool Success, string Message)> CheckInAsync(
            int studentId, int roomId)
        {
            try
            {
                using var db = new ApplicationDbContext();

                await using var transaction =
                    await db.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var student = await db.Students
                    .FirstOrDefaultAsync(s => s.StudentId == studentId);

                if (student == null)
                    return (false, "Студента не знайдено.");

                var room = await db.Rooms
                    .FirstOrDefaultAsync(r => r.RoomId == roomId);

                if (room == null)
                    return (false, "Кімнату не знайдено.");

                bool alreadyLiving = await db.Residents.AnyAsync(r =>
                    r.StudentId == studentId &&
                    r.Status == "Living" &&
                    r.CheckOutDate == null);

                if (alreadyLiving)
                    return (false,
                        "Студент уже проживає в гуртожитку.");

                int occupiedCount = await db.Residents.CountAsync(r =>
                    r.RoomId == roomId &&
                    r.Status == "Living" &&
                    r.CheckOutDate == null);

                if (occupiedCount >= room.Capacity)
                    return (false,
                        "У кімнаті немає вільних місць.");

                var newResident = new Resident
                {
                    StudentId = studentId,
                    RoomId = roomId,
                    BookingId = null,
                    CheckInDate = DateTime.Today,
                    CheckOutDate = null,
                    Status = "Living"
                };

                db.Residents.Add(newResident);

                await db.SaveChangesAsync();

                await transaction.CommitAsync();

                int freePlaces = room.Capacity - occupiedCount - 1;

                return (true,
                    $"Студента успішно заселено. " +
                    $"Вільних місць залишилося: {freePlaces}.");
            }
            catch (Exception ex)
            {
                return (false,
                    $"Помилка під час заселення: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> CheckOutAsync(
            int residentId)
        {
            try
            {
                using var db = new ApplicationDbContext();

                var resident = await db.Residents
                    .FirstOrDefaultAsync(r =>
                        r.ResidentId == residentId);

                if (resident == null)
                    return (false,
                        "Запис про мешканця не знайдено.");

                if (resident.Status != "Living" ||
                    resident.CheckOutDate != null)
                {
                    return (false,
                        "Студент уже виселений.");
                }

                resident.Status = "CheckedOut";
                resident.CheckOutDate = DateTime.Today;

                await db.SaveChangesAsync();

                return (true,
                    "Студента успішно виселено.");
            }
            catch (Exception ex)
            {
                return (false,
                    $"Помилка під час виселення: {ex.Message}");
            }
        }
    }
}
