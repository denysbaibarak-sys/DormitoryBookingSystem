
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfApp1.Data;
using WpfApp1.Models;
using System.Data;

namespace WpfApp1.Views.Employee
{
    public partial class EmployeeApplicationsView : UserControl
    {
        private List<ApplicationRow> _allApplications = new();

        public EmployeeApplicationsView()
        {
            InitializeComponent();

            Loaded += EmployeeApplicationsView_Loaded;
        }

        private async void EmployeeApplicationsView_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadApplicationsAsync();
        }

        // Завантаження заявок
        private async Task LoadApplicationsAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                _allApplications = await (
                    from a in db.Applications.AsNoTracking()
                    join s in db.Students.AsNoTracking()
                        on a.StudentId equals s.StudentId
                    join u in db.Users.AsNoTracking()
                        on s.UserId equals u.UserId
                    join r in db.Rooms.AsNoTracking()
                        on a.RoomId equals r.RoomId
                    join d in db.Dormitories.AsNoTracking()
                        on r.DormitoryId equals d.DormitoryId
                    select new ApplicationRow
                    {
                        ApplicationId = a.ApplicationId,
                        StudentId = s.StudentId,
                        RoomId = r.RoomId,

                        StudentFullName =
                            u.LastName + " " +
                            u.FirstName + " " +
                            (u.MiddleName ?? ""),

                        StudentCardNumber = s.StudentCardNumber,
                        Faculty = s.Faculty,
                        GroupName = s.GroupName,

                        DormitoryName = d.Name,
                        RoomNumber = r.RoomNumber,

                        DesiredStartDate = a.DesiredStartDate,
                        DesiredEndDate = a.DesiredEndDate,
                        ApplicationDate = a.ApplicationDate,

                        Status = a.Status,
                        Comment = a.Comment
                    }).OrderByDescending(a => a.ApplicationDate)
                    .ToListAsync();

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не вдалося завантажити заявки.\n\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Фільтрація
        private void ApplyFilter()
        {
            string selectedStatus =
                (StatusFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString()
                ?? "All";

            var filtered = selectedStatus == "All"
                ? _allApplications
                : _allApplications
                    .Where(a => a.Status == selectedStatus)
                    .ToList();

            ApplicationsGrid.ItemsSource = filtered;

            ClearDetails();
        }

        private void StatusFilter_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded)
                ApplyFilter();
        }

        private async void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            await LoadApplicationsAsync();
        }

        // Вибір заявки
        private void ApplicationsGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (ApplicationsGrid.SelectedItem is not ApplicationRow application)
            {
                ClearDetails();
                return;
            }

            ShowDetails(application);
        }

        // Відображення детальної інформації
        private void ShowDetails(ApplicationRow a)
        {
            EmptyDetailsText.Visibility = Visibility.Collapsed;
            DetailsPanel.Visibility = Visibility.Visible;

            ApplicationIdText.Text = a.ApplicationId.ToString();
            StudentNameText.Text = a.StudentFullName;
            StudentCardText.Text = a.StudentCardNumber;
            FacultyText.Text = a.Faculty;
            GroupText.Text = a.GroupName;

            DormitoryText.Text = a.DormitoryName;
            RoomText.Text = a.RoomNumber;

            PeriodText.Text =
                $"{a.DesiredStartDate:dd.MM.yyyy} — " +
                $"{a.DesiredEndDate:dd.MM.yyyy}";

            ApplicationDateText.Text =
                a.ApplicationDate.ToString("dd.MM.yyyy HH:mm");

            CommentText.Text =
                string.IsNullOrWhiteSpace(a.Comment)
                    ? "Коментар відсутній."
                    : a.Comment;

            StatusText.Text = GetStatusDisplay(a.Status);

            bool isPending = a.Status == "Pending";

            ApproveButton.IsEnabled = isPending;
            RejectButton.IsEnabled = isPending;

            ApproveButton.Opacity = isPending ? 1 : 0.5;
            RejectButton.Opacity = isPending ? 1 : 0.5;

            StatusText.Foreground = a.Status switch
            {
                "Approved" => new SolidColorBrush(
                    Color.FromRgb(40, 122, 82)),

                "Rejected" => new SolidColorBrush(
                    Color.FromRgb(185, 67, 67)),

                _ => new SolidColorBrush(
                    Color.FromRgb(190, 130, 30))
            };
        }

        private void ClearDetails()
        {
            DetailsPanel.Visibility = Visibility.Collapsed;
            EmptyDetailsText.Visibility = Visibility.Visible;
        }

        private static string GetStatusDisplay(string status)
        {
            return status switch
            {
                "Pending" => "Очікує розгляду",
                "Approved" => "Схвалена",
                "Rejected" => "Відхилена",
                _ => status
            };
        }

        // Схвалення заявки
        private async void Approve_Click(
            object sender, RoutedEventArgs e)
        {
            if (ApplicationsGrid.SelectedItem is not ApplicationRow selected)
                return;

            var confirmation = MessageBox.Show(
                $"Схвалити заявку №{selected.ApplicationId}?\n\n" +
                $"Студент: {selected.StudentFullName}\n" +
                $"Кімната: {selected.RoomNumber}",
                "Підтвердження схвалення",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
                return;

            await ApproveApplicationAsync(selected);
        }

        private async Task ApproveApplicationAsync(ApplicationRow selected)
        {
            try
            {
                using var db = new ApplicationDbContext();

                // Серіалізована транзакція для перевірки місць
                await using var transaction =
                    await db.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var application = await db.Applications
                    .FirstOrDefaultAsync(a =>
                        a.ApplicationId == selected.ApplicationId);

                if (application == null)
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show("Заявку не знайдено.");
                    return;
                }

                if (application.Status != "Pending")
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show(
                        "Ця заявка вже була опрацьована.",
                        "Інформація",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    await LoadApplicationsAsync();
                    return;
                }

                if (application.DesiredEndDate <
                    application.DesiredStartDate)
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show(
                        "Некоректний період проживання у заявці.");

                    return;
                }

                var room = await db.Rooms
                    .FirstOrDefaultAsync(r =>
                        r.RoomId == application.RoomId);

                if (room == null)
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show("Кімнату не знайдено.");
                    return;
                }

                // Перевірка, чи немає в студента активного проживання
                // Перевірка, чи не проживає студент у цей період
                bool alreadyLiving = await db.Residents.AnyAsync(r =>
    r.StudentId == application.StudentId &&
    r.BookingId == null &&
    r.CheckInDate <= application.DesiredEndDate &&
    (r.CheckOutDate == null ||
     r.CheckOutDate >= application.DesiredStartDate) &&
    (r.Status == "Living" || r.Status == "CheckedOut"));

                if (alreadyLiving)
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show(
                        "Студент уже має проживання, яке перетинається із зазначеним періодом.",
                        "Неможливо підтвердити заявку",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                // Перевірка іншого активного бронювання студента
                var studentBookings = await (
                    from b in db.Bookings
                    join a in db.Applications
                        on b.ApplicationId equals a.ApplicationId
                    where a.StudentId == application.StudentId
                          && b.Status == "Active"
                          && b.StartDate <= application.DesiredEndDate
                          && b.EndDate >= application.DesiredStartDate
                    select b.BookingId
                ).AnyAsync();

                if (studentBookings)
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show(
                        "У студента вже є активне бронювання " +
                        "на цей період.",
                        "Неможливо схвалити",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }


                // Період заявки
                DateTime periodStart = application.DesiredStartDate.Date;
                DateTime periodEnd = application.DesiredEndDate.Date;

                // Отримуємо мешканців кімнати, періоди проживання яких
                // перетинаються з періодом заявки.
                var residents = await db.Residents
                    .AsNoTracking()
                    .Where(r =>
                            r.BookingId == null &&
                        r.RoomId == room.RoomId &&
                        r.CheckInDate <= periodEnd &&
                        (r.CheckOutDate == null ||
                         r.CheckOutDate >= periodStart) &&
                        (r.Status == "Living" || r.Status == "CheckedOut"))
                    .Select(r => new OccupancyInterval
                    {
                        StudentId = r.StudentId,
                        StartDate = r.CheckInDate,
                        EndDate = r.CheckOutDate ?? periodEnd
                    })
                    .ToListAsync();

                // Отримуємо активні бронювання кімнати
                // разом із відповідними студентами.
                var bookingIntervals = await (
                    from b in db.Bookings.AsNoTracking()
                    join a in db.Applications.AsNoTracking()
                        on b.ApplicationId equals a.ApplicationId
                    where b.RoomId == room.RoomId
                          && b.Status == "Active"
                          && b.StartDate <= periodEnd
                          && b.EndDate >= periodStart
                    select new OccupancyInterval
                    {
                        StudentId = a.StudentId,
                        StartDate = b.StartDate,
                        EndDate = b.EndDate
                    }
                ).ToListAsync();

                // Об'єднуємо заселення та бронювання.
                // Один студент не повинен рахуватися двічі.
                var allIntervals = residents
                    .Concat(bookingIntervals)
                    .Select(interval => new OccupancyInterval
                    {
                        StudentId = interval.StudentId,
                        StartDate = interval.StartDate.Date < periodStart
                            ? periodStart
                            : interval.StartDate.Date,
                        EndDate = interval.EndDate.Date > periodEnd
                            ? periodEnd
                            : interval.EndDate.Date
                    })
                    .Where(interval => interval.StartDate <= interval.EndDate)
                    .ToList();

                // Перевіряємо зайнятість на кожну дату,
                // коли кількість мешканців може змінитися.
                var checkDates = allIntervals
                    .Select(interval => interval.StartDate)
                    .Append(periodStart)
                    .Distinct()
                    .OrderBy(date => date)
                    .ToList();

                int maxOccupiedPlaces = 0;

                foreach (var checkDate in checkDates)
                {
                    int occupiedOnDate = allIntervals
                        .Where(interval =>
                            interval.StartDate <= checkDate &&
                            interval.EndDate >= checkDate)
                        .Select(interval => interval.StudentId)
                        .Distinct()
                        .Count();

                    if (occupiedOnDate > maxOccupiedPlaces)
                        maxOccupiedPlaces = occupiedOnDate;
                }

                // Перевіряємо максимальну одночасну зайнятість.
                if (maxOccupiedPlaces >= room.Capacity)
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show(
                        $"У кімнаті №{room.RoomNumber} недостатньо вільних місць.\n\n" +
                        $"Місткість: {room.Capacity}\n" +
                        $"Максимальна зайнятість на обраний період: {maxOccupiedPlaces}\n\n" +
                        "У зазначений період кімната буде повністю зайнята.",
                        "Недостатньо місць",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                // Перевіряємо, чи для заявки ще не створено бронювання
                bool bookingExists = await db.Bookings.AnyAsync(b =>
                    b.ApplicationId == application.ApplicationId);

                if (bookingExists)
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show(
                        "Для цієї заявки вже існує бронювання.");

                    return;
                }

                // Створюємо бронювання
                // Створення бронювання
                var booking = new Booking
                {
                    ApplicationId = application.ApplicationId,
                    RoomId = application.RoomId,
                    StartDate = application.DesiredStartDate.Date,
                    EndDate = application.DesiredEndDate.Date,
                    BookingDate = DateTime.Now,
                    Status = "Active"
                };

                db.Bookings.Add(booking);

                await db.SaveChangesAsync();

                // Автоматичне створення мешканця
                var resident = new Resident
                {
                    StudentId = application.StudentId,
                    BookingId = booking.BookingId,
                    RoomId = application.RoomId,
                    CheckInDate = application.DesiredStartDate.Date,
                    CheckOutDate = null,
                    Status = "Living"
                };

                db.Residents.Add(resident);

                // Підтвердження заявки
                application.Status = "Approved";

                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                MessageBox.Show(
                    "Заявку успішно схвалено.\nБронювання створено.",
                    "Успіх",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await LoadApplicationsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка під час схвалення заявки:\n\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Відхилення заявки
        private async void Reject_Click(
            object sender, RoutedEventArgs e)
        {
            if (ApplicationsGrid.SelectedItem is not ApplicationRow selected)
                return;

            var confirmation = MessageBox.Show(
                $"Відхилити заявку №{selected.ApplicationId}?\n\n" +
                $"Студент: {selected.StudentFullName}",
                "Підтвердження відхилення",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirmation != MessageBoxResult.Yes)
                return;

            try
            {
                using var db = new ApplicationDbContext();

                var application = await db.Applications
                    .FirstOrDefaultAsync(a =>
                        a.ApplicationId == selected.ApplicationId);

                if (application == null)
                {
                    MessageBox.Show("Заявку не знайдено.");
                    return;
                }

                if (application.Status != "Pending")
                {
                    MessageBox.Show(
                        "Ця заявка вже була опрацьована.");

                    await LoadApplicationsAsync();
                    return;
                }

                application.Status = "Rejected";

                await db.SaveChangesAsync();

                MessageBox.Show(
                    "Заявку відхилено.",
                    "Інформація",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await LoadApplicationsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не вдалося відхилити заявку:\n\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        // Інтервал проживання або бронювання
        private class OccupancyInterval
        {
            public int StudentId { get; set; }

            public DateTime StartDate { get; set; }

            public DateTime EndDate { get; set; }
        }
        // Модель для відображення даних у таблиці
        private class ApplicationRow
        {
            public int ApplicationId { get; set; }

            public int StudentId { get; set; }

            public int RoomId { get; set; }

            public string StudentFullName { get; set; } = "";

            public string StudentCardNumber { get; set; } = "";

            public string Faculty { get; set; } = "";

            public string GroupName { get; set; } = "";

            public string DormitoryName { get; set; } = "";

            public string RoomNumber { get; set; } = "";

            public DateTime DesiredStartDate { get; set; }

            public DateTime DesiredEndDate { get; set; }

            public DateTime ApplicationDate { get; set; }

            public string Status { get; set; } = "";

            public string? Comment { get; set; }

            public string StatusDisplay => GetStatusDisplay(Status);
        }
    }
}
