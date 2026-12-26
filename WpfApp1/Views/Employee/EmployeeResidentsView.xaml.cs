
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
    public partial class EmployeeResidentsView : UserControl
    {
        private List<ResidentRow> _allResidents = new();

        public EmployeeResidentsView()
        {
            InitializeComponent();

            Loaded += EmployeeResidentsView_Loaded;
        }

        // Завантаження даних
        private async void EmployeeResidentsView_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadResidentsAsync();
        }

        private async Task LoadResidentsAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                var residents = await db.Residents
                    .AsNoTracking()
                    .Include(r => r.Student)
                        .ThenInclude(s => s.User)
                    .Include(r => r.Room)
                        .ThenInclude(room => room.Dormitory)
                    .OrderByDescending(r => r.CheckInDate)
                    .ToListAsync();

                _allResidents = residents.Select(r =>
                {
                    string status;

                    if (r.Status == "CheckedOut")
                    {
                        status = "Виселений";
                    }
                    else if (r.Status == "Living" &&
                             r.CheckInDate.Date > DateTime.Today)
                    {
                        status = "Заплановане заселення";
                    }
                    else if (r.Status == "Living" &&
                             r.CheckInDate.Date <= DateTime.Today &&
                             r.CheckOutDate == null)
                    {
                        status = "Проживає";
                    }
                    else
                    {
                        status = r.Status;
                    }

                    return new ResidentRow
                    {
                        ResidentId = r.ResidentId,
                        StudentId = r.StudentId,

                        FullName =
                            $"{r.Student.User.LastName} " +
                            $"{r.Student.User.FirstName} " +
                            $"{r.Student.User.MiddleName}",

                        StudentCardNumber =
                            r.Student.StudentCardNumber,

                        GroupName = r.Student.GroupName,

                        Faculty = r.Student.Faculty,

                        Email = r.Student.User.Email,

                        Phone = r.Student.User.Phone,

                        Username = r.Student.User.Username,

                        DormitoryName = r.Room.Dormitory.Name,

                        RoomNumber = r.Room.RoomNumber.ToString(),

                        CheckInDate = r.CheckInDate,

                        CheckOutDate = r.CheckOutDate,

                        DisplayStatus = status
                    };
                }).ToList();

                LoadFilters();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження мешканців:\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Заповнення фільтрів
        private void LoadFilters()
        {
            DormitoryFilter.Items.Clear();
            DormitoryFilter.Items.Add("Усі");
            DormitoryFilter.SelectedIndex = 0;

            foreach (var dormitory in _allResidents
                         .Select(r => r.DormitoryName)
                         .Where(x => !string.IsNullOrWhiteSpace(x))
                         .Distinct()
                         .OrderBy(x => x))
            {
                DormitoryFilter.Items.Add(dormitory);
            }

            RoomFilter.Items.Clear();
            RoomFilter.Items.Add("Усі");
            RoomFilter.SelectedIndex = 0;

            foreach (var room in _allResidents
                         .Select(r => r.RoomNumber)
                         .Distinct()
                         .OrderBy(x => x))
            {
                RoomFilter.Items.Add(room);
            }
        }

        // Пошук і фільтрація
        private void ApplyFilters()
        {
            string search = SearchBox.Text.Trim().ToLower();

            string dormitory =
                DormitoryFilter.SelectedItem?.ToString() ?? "Усі";

            string room =
                RoomFilter.SelectedItem?.ToString() ?? "Усі";

            string status =
                (StatusFilter.SelectedItem as ComboBoxItem)
                ?.Content?.ToString() ?? "Усі";

            var filtered = _allResidents.Where(r =>
            {
                bool matchesSearch =
                    string.IsNullOrEmpty(search) ||
                    r.FullName.ToLower().Contains(search) ||
                    (r.StudentCardNumber ?? "")
                        .ToLower().Contains(search);

                bool matchesDormitory =
                    dormitory == "Усі" ||
                    r.DormitoryName == dormitory;

                bool matchesRoom =
                    room == "Усі" ||
                    r.RoomNumber == room;

                bool matchesStatus =
                    status == "Усі" ||
                    r.DisplayStatus == status;

                return matchesSearch &&
                       matchesDormitory &&
                       matchesRoom &&
                       matchesStatus;
            }).ToList();

            ResidentsGrid.ItemsSource = filtered;
        }

        private void SearchBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void Filter_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded)
                ApplyFilters();
        }

        // Перегляд картки студента та історії проживання
        private async void Details_Click(
            object sender, RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not ResidentRow selected)
                return;

            try
            {
                using var db = new ApplicationDbContext();

                var history = await db.Residents
                    .AsNoTracking()
                    .Include(r => r.Room)
                        .ThenInclude(room => room.Dormitory)
                    .Where(r => r.StudentId == selected.StudentId)
                    .OrderByDescending(r => r.CheckInDate)
                    .ToListAsync();

                string historyText = string.Join(
                    "\n",
                    history.Select((r, index) =>
                    {
                        string status =
                            r.Status == "CheckedOut"
                                ? "Виселений"
                                : r.CheckInDate.Date > DateTime.Today
                                    ? "Заплановане заселення"
                                    : r.Status == "Living" &&
                                      r.CheckOutDate == null
                                        ? "Проживає"
                                        : r.Status;

                        string checkOut =
                            r.CheckOutDate.HasValue
                                ? r.CheckOutDate.Value.ToString("dd.MM.yyyy")
                                : "Не вказано";

                        return
                            $"{index + 1}. {r.Room.Dormitory.Name}, " +
                            $"кімната {r.Room.RoomNumber}\n" +
                            $"   Заселення: {r.CheckInDate:dd.MM.yyyy}\n" +
                            $"   Виселення: {checkOut}\n" +
                            $"   Статус: {status}";
                    }));

                string details =
                    $"ПЕРСОНАЛЬНА ІНФОРМАЦІЯ\n\n" +
                    $"ПІБ: {selected.FullName}\n" +
                    $"Email: {selected.Email}\n" +
                    $"Телефон: {selected.Phone}\n" +
                    $"Логін: {selected.Username}\n\n" +

                    $"НАВЧАЛЬНА ІНФОРМАЦІЯ\n\n" +
                    $"Студентський квиток: {selected.StudentCardNumber}\n" +
                    $"Група: {selected.GroupName}\n" +
                    $"Факультет: {selected.Faculty}\n\n" +

                    $"ІСТОРІЯ ПРОЖИВАННЯ\n\n" +
                    (string.IsNullOrWhiteSpace(historyText)
                        ? "Історія проживання відсутня."
                        : historyText);

                MessageBox.Show(
                    details,
                    "Інформація про мешканця",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка отримання інформації:\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Модель рядка таблиці
        private class ResidentRow
        {
            public int ResidentId { get; set; }

            public int StudentId { get; set; }

            public string FullName { get; set; } = "";

            public string StudentCardNumber { get; set; } = "";

            public string GroupName { get; set; } = "";

            public string Faculty { get; set; } = "";

            public string Email { get; set; } = "";

            public string Phone { get; set; } = "";

            public string Username { get; set; } = "";

            public string DormitoryName { get; set; } = "";

            public string RoomNumber { get; set; } = "";

            public DateTime CheckInDate { get; set; }

            public DateTime? CheckOutDate { get; set; }

            public string DisplayStatus { get; set; } = "";
        }
    }
}
