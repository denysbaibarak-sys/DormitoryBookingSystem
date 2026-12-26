
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using WpfApp1.Data;

namespace WpfApp1.Views.Admin
{
    public partial class StatisticsReportsWindow : Window
    {
        public StatisticsReportsWindow()
        {
            InitializeComponent();
            Loaded += StatisticsReportsWindow_Loaded;
        }

        private async void StatisticsReportsWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadStatisticsAsync();
        }

        private async Task LoadStatisticsAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                // 1. Завантаження гуртожитків
                var dormitories = await db.Dormitories
                    .AsNoTracking()
                    .Select(d => new DormitoryData
                    {
                        DormitoryId = d.DormitoryId,
                        Name = d.Name
                    })
                    .ToListAsync();

                // 2. Завантаження кімнат
                var rooms = await db.Rooms
                    .AsNoTracking()
                    .Select(r => new RoomData
                    {
                        RoomId = r.RoomId,
                        DormitoryId = r.DormitoryId,
                        Capacity = r.Capacity
                    })
                    .ToListAsync();

                // 3. Завантаження фактичних мешканців
                var residents = await db.Residents
                    .AsNoTracking()
                    .Where(r =>
                        r.Status == "Living" &&
                        r.CheckOutDate == null)
                    .Select(r => new ResidentData
                    {
                        StudentId = r.StudentId,
                        RoomId = r.RoomId
                    })
                    .ToListAsync();

                // 4. Завантаження студентів
                var students = await db.Students
                    .AsNoTracking()
                    .Select(s => new StudentData
                    {
                        StudentId = s.StudentId,
                        Faculty = s.Faculty
                    })
                    .ToListAsync();

                // Унікальні студенти, які проживають
                var livingStudentIds = residents
                    .Select(r => r.StudentId)
                    .Distinct()
                    .ToHashSet();

                LoadGeneralStatistics(
                    dormitories.Count,
                    rooms,
                    residents);

                LoadDormitoryStatistics(
                    dormitories,
                    rooms,
                    residents);

                LoadStudentStatistics(
                    students,
                    livingStudentIds);

                UpdatedText.Text =
                    $"Останнє оновлення: {DateTime.Now:dd.MM.yyyy HH:mm}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження статистики:\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ==========================================
        // 1. ЗАГАЛЬНА СТАТИСТИКА
        // ==========================================

        private void LoadGeneralStatistics(
            int dormitoriesCount,
            List<RoomData> rooms,
            List<ResidentData> residents)
        {
            int roomsCount = rooms.Count;

            int totalCapacity = rooms.Sum(r => r.Capacity);

            // Враховуємо тільки мешканців,
            // чиї кімнати присутні у системі
            var roomIds = rooms
                .Select(r => r.RoomId)
                .ToHashSet();

            int occupiedCount = residents
                .Count(r => roomIds.Contains(r.RoomId));

            int freeCount = Math.Max(
                0, totalCapacity - occupiedCount);

            double occupancyPercent = totalCapacity > 0
                ? occupiedCount * 100.0 / totalCapacity
                : 0;

            DormitoriesCountText.Text =
                dormitoriesCount.ToString();

            RoomsCountText.Text =
                roomsCount.ToString();

            CapacityCountText.Text =
                totalCapacity.ToString();

            OccupiedCountText.Text =
                occupiedCount.ToString();

            FreeCountText.Text =
                freeCount.ToString();

            OccupancyPercentText.Text =
                $"{occupancyPercent:F1}%";

            TotalOccupancyBar.Value =
                Math.Min(100, occupancyPercent);
        }

        // ==========================================
        // 2. СТАТИСТИКА ПО ГУРТОЖИТКАХ
        // ==========================================

        private void LoadDormitoryStatistics(
            List<DormitoryData> dormitories,
            List<RoomData> rooms,
            List<ResidentData> residents)
        {
            var result = new List<DormitoryStatisticsRow>();

            foreach (var dormitory in dormitories)
            {
                var dormitoryRooms = rooms
                    .Where(r => r.DormitoryId == dormitory.DormitoryId)
                    .ToList();

                var dormitoryRoomIds = dormitoryRooms
                    .Select(r => r.RoomId)
                    .ToHashSet();

                int capacity = dormitoryRooms.Sum(r => r.Capacity);

                int occupied = residents
                    .Count(r => dormitoryRoomIds.Contains(r.RoomId));

                int free = Math.Max(0, capacity - occupied);

                double percent = capacity > 0
                    ? occupied * 100.0 / capacity
                    : 0;

                result.Add(new DormitoryStatisticsRow
                {
                    DormitoryName = dormitory.Name,
                    RoomsCount = dormitoryRooms.Count,
                    Capacity = capacity,
                    Occupied = occupied,
                    Free = free,
                    OccupancyPercent = percent
                });
            }

            DormitoriesGrid.ItemsSource = result;
        }

        // ==========================================
        // 3. СТАТИСТИКА СТУДЕНТІВ
        // ==========================================

        private void LoadStudentStatistics(
            List<StudentData> students,
            HashSet<int> livingStudentIds)
        {
            int totalStudents = students.Count;

            // Кількість унікальних студентів,
            // які фактично проживають у гуртожитку
            int livingCount = students
                .Count(s => livingStudentIds.Contains(s.StudentId));

            int withoutRoom = Math.Max(
                0, totalStudents - livingCount);

            StudentsTotalText.Text =
                totalStudents.ToString();

            StudentsLivingText.Text =
                livingCount.ToString();

            StudentsWithoutRoomText.Text =
                withoutRoom.ToString();

            // Розподіл за факультетами
            var facultyStatistics = students
                .GroupBy(s =>
                    string.IsNullOrWhiteSpace(s.Faculty)
                        ? "Не вказано"
                        : s.Faculty.Trim())
                .Select(group =>
                {
                    int facultyTotal = group.Count();

                    int facultyLiving = group.Count(s =>
                        livingStudentIds.Contains(s.StudentId));

                    return new FacultyStatisticsRow
                    {
                        FacultyName = group.Key,
                        StudentsCount = facultyTotal,
                        LivingCount = facultyLiving,
                        WithoutRoomCount =
                            facultyTotal - facultyLiving
                    };
                })
                .OrderBy(f => f.FacultyName)
                .ToList();

            FacultyGrid.ItemsSource = facultyStatistics;
        }

        // ==========================================
        // КНОПКИ
        // ==========================================

        private async void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            await LoadStatisticsAsync();
        }

        private void Close_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }

        // ==========================================
        // ВНУТРІШНІ МОДЕЛІ ДАНИХ
        // ==========================================

        private class DormitoryData
        {
            public int DormitoryId { get; set; }
            public string Name { get; set; } = "";
        }

        private class RoomData
        {
            public int RoomId { get; set; }
            public int DormitoryId { get; set; }
            public int Capacity { get; set; }
        }

        private class ResidentData
        {
            public int StudentId { get; set; }
            public int RoomId { get; set; }
        }

        private class StudentData
        {
            public int StudentId { get; set; }
            public string? Faculty { get; set; }
        }

        // Модель таблиці гуртожитків
        public class DormitoryStatisticsRow
        {
            public string DormitoryName { get; set; } = "";
            public int RoomsCount { get; set; }
            public int Capacity { get; set; }
            public int Occupied { get; set; }
            public int Free { get; set; }
            public double OccupancyPercent { get; set; }
        }

        // Модель таблиці факультетів
        public class FacultyStatisticsRow
        {
            public string FacultyName { get; set; } = "";
            public int StudentsCount { get; set; }
            public int LivingCount { get; set; }
            public int WithoutRoomCount { get; set; }
        }
    }
}
