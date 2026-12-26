
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using WpfApp1.Data;
using WpfApp1.Models;

namespace WpfApp1.Views.Employee
{
    public partial class EmployeeRoomsView : UserControl
    {
        private List<RoomRow> _allRooms = new();

        private readonly Dictionary<int, List<ResidentRow>>
            _residentsByRoom = new();

        private readonly Dictionary<int, List<BookingRow>>
            _bookingsByRoom = new();

        public EmployeeRoomsView()
        {
            InitializeComponent();

            Loaded += async (s, e) => await LoadDataAsync();
        }

        // Завантаження інформації
        private async Task LoadDataAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                DateTime today = DateTime.Today;

                var rooms = await db.Rooms
                    .AsNoTracking()
                    .Include(r => r.Dormitory)
                    .OrderBy(r => r.Dormitory.Name)
                    .ThenBy(r => r.Floor)
                    .ThenBy(r => r.RoomNumber)
                    .ToListAsync();



                var residents = await db.Residents
    .AsNoTracking()
    .Include(r => r.Student)
        .ThenInclude(s => s.User)
    .Where(r =>
        r.Status == "Living" &&
        r.CheckInDate <= today &&
        r.CheckOutDate == null)
    .ToListAsync();

                var bookings = await db.Bookings
                    .AsNoTracking()
                    .Where(b =>
                        b.Status == "Active" &&
                        b.EndDate >= today)
                    .ToListAsync();

                _residentsByRoom.Clear();
                _bookingsByRoom.Clear();

                foreach (var group in residents.GroupBy(r => r.RoomId))
                {
                    _residentsByRoom[group.Key] = group
                        .Select(r => new ResidentRow
                        {
                            FullName =
                                $"{r.Student.User.LastName} " +
                                $"{r.Student.User.FirstName} " +
                                $"{r.Student.User.MiddleName}",

                            StudentCardNumber =
                                r.Student.StudentCardNumber,

                            GroupName = r.Student.GroupName
                        })
                        .ToList();
                }

                foreach (var group in bookings.GroupBy(b => b.RoomId))
                {
                    _bookingsByRoom[group.Key] = group
                        .OrderBy(b => b.StartDate)
                        .Select(b => new BookingRow
                        {
                            BookingId = b.BookingId,
                            ApplicationId = b.ApplicationId,
                            StartDate = b.StartDate.ToString("dd.MM.yyyy"),
                            EndDate = b.EndDate.ToString("dd.MM.yyyy")
                        })
                        .ToList();
                }

                _allRooms = rooms.Select(room =>
                {
                    int occupied = residents.Count(r =>
                        r.RoomId == room.RoomId);

                    int bookingCount = bookings.Count(b =>
                        b.RoomId == room.RoomId);

                    string status;

                    if (occupied >= room.Capacity)
                        status = "Повністю заселена";
                    else if (occupied > 0)
                        status = "Частково заселена";
                    else
                        status = "Вільна";

                    return new RoomRow
                    {
                        RoomId = room.RoomId,
                        DormitoryName = room.Dormitory.Name,
                        RoomNumber = room.RoomNumber,
                        Floor = room.Floor,
                        Capacity = room.Capacity,
                        Occupied = occupied,
                        Available = Math.Max(0, room.Capacity - occupied),
                        BookingCount = bookingCount,
                        RoomType = room.RoomType,
                        MonthlyPrice = room.MonthlyPrice,
                        Description = room.Description,
                        Status = status
                    };
                }).ToList();

                // Загальна статистика
                RoomsCountText.Text = _allRooms.Count.ToString();

                CapacityText.Text = _allRooms.Sum(r => r.Capacity).ToString();

                OccupiedText.Text = _allRooms.Sum(r => r.Occupied).ToString();

                AvailableText.Text = _allRooms.Sum(r => r.Available).ToString();

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося завантажити інформацію про кімнати.\n\n" +
                    ex.Message,
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Фільтрація
        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (RoomsGrid == null)
                return;

            string roomSearch =
                SearchRoomBox.Text.Trim().ToLower();

            string dormitorySearch =
                SearchDormitoryBox.Text.Trim().ToLower();

            string floorSearch =
                SearchFloorBox.Text.Trim();

            string status =
                (StatusFilter.SelectedItem as ComboBoxItem)?
                .Content?.ToString() ?? "Усі";

            var filtered = _allRooms.Where(r =>
                (string.IsNullOrEmpty(roomSearch) ||
                 r.RoomNumber.ToLower().Contains(roomSearch)) &&

                (string.IsNullOrEmpty(dormitorySearch) ||
                 r.DormitoryName.ToLower().Contains(dormitorySearch)) &&

                (string.IsNullOrEmpty(floorSearch) ||
                 r.Floor.ToString().Contains(floorSearch)) &&

                (status == "Усі" || r.Status == status)
            ).ToList();

            RoomsGrid.ItemsSource = filtered;
        }

        // Вибір кімнати
        private void RoomsGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (RoomsGrid.SelectedItem is not RoomRow room)
                return;

            RoomDetailsText.Text =
                $"Гуртожиток: {room.DormitoryName}\n" +
                $"Кімната: {room.RoomNumber}\n" +
                $"Поверх: {room.Floor}\n" +
                $"Тип: {room.RoomType}\n" +
                $"Місткість: {room.Capacity}\n" +
                $"Зайнято місць: {room.Occupied}\n" +
                $"Вільно місць: {room.Available}\n" +
                $"Вартість за місяць: {room.MonthlyPrice:N2} грн\n" +
                $"Опис: {room.Description ?? "Не вказано"}\n" +
                $"Стан: {room.Status}";

            ResidentsGrid.ItemsSource =
                _residentsByRoom.TryGetValue(room.RoomId, out var residents)
                    ? residents
                    : new List<ResidentRow>();

            BookingsGrid.ItemsSource =
                _bookingsByRoom.TryGetValue(room.RoomId, out var bookings)
                    ? bookings
                    : new List<BookingRow>();
        }

        // Модель рядка кімнати
        private class RoomRow
        {
            public int RoomId { get; set; }
            public string DormitoryName { get; set; }
            public string RoomNumber { get; set; }
            public int Floor { get; set; }
            public int Capacity { get; set; }
            public int Occupied { get; set; }
            public int Available { get; set; }
            public int BookingCount { get; set; }
            public string RoomType { get; set; }
            public decimal MonthlyPrice { get; set; }
            public string Description { get; set; }
            public string Status { get; set; }
        }

        // Модель мешканця
        private class ResidentRow
        {
            public string FullName { get; set; }
            public string StudentCardNumber { get; set; }
            public string GroupName { get; set; }
        }

        // Модель бронювання
        private class BookingRow
        {
            public int BookingId { get; set; }
            public int ApplicationId { get; set; }
            public string StartDate { get; set; }
            public string EndDate { get; set; }
        }
    }
}
