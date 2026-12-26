
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using WpfApp1.Data;
using WpfApp1.Services;

namespace WpfApp1.Views.Admin.Dormitories
{
    public partial class RoomResidentsWindow : Window
    {
        private readonly int _roomId;

        private readonly ResidentService _residentService =
            new ResidentService();

        public bool HasChanges { get; private set; }
        private void RoomResidentsWindow_Closing(
    object? sender,
    System.ComponentModel.CancelEventArgs e)
        {
            DialogResult = HasChanges;
        }
        public RoomResidentsWindow(int roomId)
        {
            InitializeComponent();

            _roomId = roomId;

            Loaded += RoomResidentsWindow_Loaded;
            Closing += RoomResidentsWindow_Closing;
        }

        private async void RoomResidentsWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                var room = await db.Rooms
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.RoomId == _roomId);

                if (room == null)
                {
                    MessageBox.Show("Кімнату не знайдено.");
                    Close();
                    return;
                }

                TitleText.Text =
                    $"Мешканці кімнати №{room.RoomNumber}";

                // 1. Фактичні мешканці вибраної кімнати
                var residents = await (
                    from roomResident in db.Residents
                    join student in db.Students
                        on roomResident.StudentId equals student.StudentId
                    join user in db.Users
                        on student.UserId equals user.UserId
                    where roomResident.RoomId == _roomId
                          && roomResident.Status == "Living"
                          && roomResident.CheckOutDate == null
                    orderby user.LastName, user.FirstName
                    select new ResidentRow
                    {
                        ResidentId = roomResident.ResidentId,
                        StudentId = student.StudentId,
                        FullName =
                            user.FirstName + " " + user.LastName,
                        StudentCardNumber =
                            student.StudentCardNumber,
                        GroupName = student.GroupName,
                        CheckInDate = roomResident.CheckInDate
                    }
                ).ToListAsync();

                ResidentsGrid.ItemsSource = residents;

                // 2. Усі студенти, які ще ніде не проживають
                var availableStudents = await (
                    from student in db.Students
                    join user in db.Users
                        on student.UserId equals user.UserId
                    where !db.Residents.Any(r =>
                        r.StudentId == student.StudentId &&
                        r.Status == "Living" &&
                        r.CheckOutDate == null)
                    orderby user.LastName, user.FirstName
                    select new AvailableStudentRow
                    {
                        StudentId = student.StudentId,
                        FullName =
                            user.FirstName + " " + user.LastName,
                        StudentCardNumber =
                            student.StudentCardNumber,
                        GroupName = student.GroupName
                    }
                ).ToListAsync();

                BookingsGrid.ItemsSource = availableStudents;

                // 3. Інформація про зайнятість кімнати
                int occupiedCount = residents.Count;

                int freePlaces = Math.Max(
                    0, room.Capacity - occupiedCount);

                RoomInfoText.Text =
                    $"Місткість: {room.Capacity} | " +
                    $"Зайнято: {occupiedCount} | " +
                    $"Вільно: {freePlaces}";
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

        // Заселення студента
        private async void CheckIn_Click(
            object sender, RoutedEventArgs e)
        {
            if (BookingsGrid.SelectedItem
                is not AvailableStudentRow selected)
            {
                MessageBox.Show(
                    "Виберіть студента для заселення.");

                return;
            }

            var confirmation = MessageBox.Show(
                $"Заселити студента {selected.FullName}?",
                "Підтвердження заселення",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
                return;

            var result = await _residentService.CheckInAsync(
                selected.StudentId,
                _roomId);

            MessageBox.Show(
                result.Message,
                result.Success ? "Успішно" : "Помилка",
                MessageBoxButton.OK,
                result.Success
                    ? MessageBoxImage.Information
                    : MessageBoxImage.Warning);

            if (result.Success)
            {
                HasChanges = true;
                await LoadDataAsync();
            }
        }

        // Виселення студента
        private async void CheckOut_Click(
            object sender, RoutedEventArgs e)
        {
            if (ResidentsGrid.SelectedItem
                is not ResidentRow selected)
            {
                MessageBox.Show(
                    "Виберіть мешканця для виселення.");

                return;
            }

            var confirmation = MessageBox.Show(
                $"Виселити студента {selected.FullName}?",
                "Підтвердження виселення",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
                return;

            var result = await _residentService.CheckOutAsync(
                selected.ResidentId);

            MessageBox.Show(
                result.Message,
                result.Success ? "Успішно" : "Помилка",
                MessageBoxButton.OK,
                result.Success
                    ? MessageBoxImage.Information
                    : MessageBoxImage.Warning);

            if (result.Success)
            {
                HasChanges = true;
                await LoadDataAsync();
            }
        }

        private void Close_Click(
            object sender, RoutedEventArgs e)
        {
            DialogResult = HasChanges;
        }

        // Модель верхнього списку
        public class ResidentRow
        {
            public int ResidentId { get; set; }

            public int StudentId { get; set; }

            public string FullName { get; set; } = "";

            public string StudentCardNumber { get; set; } = "";

            public string GroupName { get; set; } = "";

            public DateTime CheckInDate { get; set; }
        }

        // Модель нижнього списку
        public class AvailableStudentRow
        {
            public int StudentId { get; set; }

            public string FullName { get; set; } = "";

            public string StudentCardNumber { get; set; } = "";

            public string GroupName { get; set; } = "";
        }
    }
}
