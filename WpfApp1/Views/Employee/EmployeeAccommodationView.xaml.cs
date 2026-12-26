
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
    public partial class EmployeeAccommodationView : UserControl
    {
        private List<AccommodationRow> _allResidents = new();

        public EmployeeAccommodationView()
        {
            InitializeComponent();

            Loaded += EmployeeAccommodationView_Loaded;
        }

        // Завантаження сторінки
        private async void EmployeeAccommodationView_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        // Завантаження записів про проживання
        private async Task LoadDataAsync()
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
                    .Include(r => r.Booking)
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

                    return new AccommodationRow
                    {
                        ResidentId = r.ResidentId,
                        StudentId = r.StudentId,
                        BookingId = r.BookingId,

                        FullName =
                            $"{r.Student.User.LastName} " +
                            $"{r.Student.User.FirstName} " +
                            $"{r.Student.User.MiddleName}",

                        StudentCardNumber =
                            r.Student.StudentCardNumber,

                        GroupName = r.Student.GroupName,

                        DormitoryName = r.Room.Dormitory.Name,

                        RoomNumber = r.Room.RoomNumber.ToString(),

                        CheckInDate = r.CheckInDate,

                        CheckOutDate = r.CheckOutDate,

                        BookingEndDate = r.Booking?.EndDate,

                        DisplayStatus = status,

                        Email = r.Student.User.Email,

                        Phone = r.Student.User.Phone,

                        Faculty = r.Student.Faculty
                    };
                }).ToList();

                LoadFilters();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження даних:\n{ex.Message}",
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

        // Фільтрація даних
        private void ApplyFilters()
        {
            string search = SearchBox.Text.Trim().ToLower();

            string dormitory =
                DormitoryFilter.SelectedItem?.ToString() ?? "Усі";

            string room =
                RoomFilter.SelectedItem?.ToString() ?? "Усі";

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

                return matchesSearch &&
                       matchesDormitory &&
                       matchesRoom;
            }).ToList();

            // Поточні мешканці
            CurrentResidentsGrid.ItemsSource = filtered
                .Where(r => r.DisplayStatus == "Проживає")
                .ToList();

            // Майбутні заселення
            UpcomingResidentsGrid.ItemsSource = filtered
                .Where(r => r.DisplayStatus == "Заплановане заселення")
                .ToList();

            // Історія всіх проживань
            HistoryResidentsGrid.ItemsSource = filtered;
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

        // Оновлення інформації
        private async void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private void AccommodationTabs_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        // Перегляд інформації про проживання
        private void Details_Click(
            object sender, RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not AccommodationRow resident)
                return;

            string checkout = resident.CheckOutDate.HasValue
                ? resident.CheckOutDate.Value.ToString("dd.MM.yyyy")
                : "Не виселений";

            string details =
                $"ІНФОРМАЦІЯ ПРО СТУДЕНТА\n\n" +
                $"ПІБ: {resident.FullName}\n" +
                $"Студентський квиток: {resident.StudentCardNumber}\n" +
                $"Група: {resident.GroupName}\n" +
                $"Факультет: {resident.Faculty}\n" +
                $"Email: {resident.Email}\n" +
                $"Телефон: {resident.Phone}\n\n" +

                $"ІНФОРМАЦІЯ ПРО ПРОЖИВАННЯ\n\n" +
                $"Гуртожиток: {resident.DormitoryName}\n" +
                $"Кімната: {resident.RoomNumber}\n" +
                $"Дата заселення: {resident.CheckInDate:dd.MM.yyyy}\n" +
                $"Дата виселення: {checkout}\n" +
                $"Заплановане завершення бронювання: " +
                $"{(resident.BookingEndDate.HasValue ? resident.BookingEndDate.Value.ToString("dd.MM.yyyy") : "Не вказано")}\n" +
                $"Статус: {resident.DisplayStatus}";

            MessageBox.Show(
                details,
                "Інформація про проживання",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        // Виселення студента
        private async void Checkout_Click(
            object sender, RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not AccommodationRow resident)
                return;

            var result = MessageBox.Show(
                $"Ви дійсно бажаєте виселити студента?\n\n" +
                $"ПІБ: {resident.FullName}\n" +
                $"Гуртожиток: {resident.DormitoryName}\n" +
                $"Кімната: {resident.RoomNumber}\n\n" +
                $"Датою виселення буде {DateTime.Today:dd.MM.yyyy}.",
                "Підтвердження виселення",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            await CheckoutResidentAsync(resident.ResidentId);
        }

        // Збереження виселення у БД
        private async Task CheckoutResidentAsync(int residentId)
        {
            try
            {
                using var db = new ApplicationDbContext();

                using var transaction =
                    await db.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                var resident = await db.Residents
                    .Include(r => r.Booking)
                    .FirstOrDefaultAsync(r =>
                        r.ResidentId == residentId);

                if (resident == null)
                {
                    MessageBox.Show(
                        "Запис про проживання не знайдено.",
                        "Помилка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                if (resident.Status != "Living" ||
                    resident.CheckOutDate != null ||
                    resident.CheckInDate.Date > DateTime.Today)
                {
                    MessageBox.Show(
                        "Цей студент не має активного проживання, " +
                        "яке можна завершити.",
                        "Помилка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                // Завершення проживання
                resident.Status = "CheckedOut";
                resident.CheckOutDate = DateTime.Today;

                // Завершення пов'язаного бронювання
                if (resident.Booking != null &&
                    resident.Booking.Status == "Active")
                {
                    resident.Booking.Status = "Completed";
                }

                await db.SaveChangesAsync();

                await transaction.CommitAsync();

                MessageBox.Show(
                    "Студента успішно виселено.",
                    "Результат операції",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка під час виселення:\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Модель відображення запису
        private class AccommodationRow
        {
            public int ResidentId { get; set; }

            public int StudentId { get; set; }

            public int? BookingId { get; set; }

            public string FullName { get; set; } = "";

            public string StudentCardNumber { get; set; } = "";

            public string GroupName { get; set; } = "";

            public string Faculty { get; set; } = "";

            public string Email { get; set; } = "";

            public string Phone { get; set; } = "";

            public string DormitoryName { get; set; } = "";

            public string RoomNumber { get; set; } = "";

            public DateTime CheckInDate { get; set; }

            public DateTime? CheckOutDate { get; set; }

            public DateTime? BookingEndDate { get; set; }

            public string DisplayStatus { get; set; } = "";
        }
    }
}
