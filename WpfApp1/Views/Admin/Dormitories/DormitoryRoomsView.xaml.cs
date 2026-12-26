
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using WpfApp1.Data;
using WpfApp1.Services;

namespace WpfApp1.Views.Admin.Dormitories
{
    public partial class DormitoryRoomsView : UserControl
    {
        private readonly int _dormitoryId;

        public DormitoryRoomsView(int dormitoryId)
        {
            InitializeComponent();

            _dormitoryId = dormitoryId;

            Loaded += DormitoryRoomsView_Loaded;
        }

        private async void DormitoryRoomsView_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadDormitoryAsync();
            await LoadRoomsAsync();
        }

        private async Task LoadDormitoryAsync()
        {
            using var db = new ApplicationDbContext();

            var dormitory = await db.Dormitories
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    d => d.DormitoryId == _dormitoryId);

            if (dormitory == null)
            {
                MessageBox.Show("Гуртожиток не знайдено.");
                return;
            }

            DormitoryNameText.Text = dormitory.Name;
            DormitoryAddressText.Text = dormitory.Address;
        }


        private async Task LoadRoomsAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                var roomsData = await db.Rooms
                    .AsNoTracking()
                    .Where(r => r.DormitoryId == _dormitoryId)
                    .OrderBy(r => r.Floor)
                    .ThenBy(r => r.RoomNumber)
                    .Select(r => new
                    {
                        r.RoomId,
                        r.RoomNumber,
                        r.Floor,
                        r.Capacity,
                        r.MonthlyPrice,
                        r.RoomType,
                        r.ImagePath
                    })
                    .ToListAsync();

                // Отримуємо кількість фактично заселених студентів
                // для кожної кімнати.
                var occupancyData = await (
                    from resident in db.Residents.AsNoTracking()
                    join booking in db.Bookings.AsNoTracking()
                        on resident.BookingId equals booking.BookingId
                    where resident.Status == "Living"
                    group resident by booking.RoomId into grouped
                    select new
                    {
                        RoomId = grouped.Key,
                        OccupiedCount = grouped.Count()
                    }
                ).ToListAsync();

                var occupancyDictionary = occupancyData
                    .ToDictionary(x => x.RoomId, x => x.OccupiedCount);

                var rooms = roomsData.Select(r =>
                {
                    int occupied = occupancyDictionary.TryGetValue(
                        r.RoomId, out int count) ? count : 0;

                    int free = Math.Max(0, r.Capacity - occupied);

                    string status;

                    if (occupied == 0)
                        status = "Вільна";
                    else if (occupied >= r.Capacity)
                        status = "Повністю заселена";
                    else
                        status = "Частково заселена";

                    return new
                    {
                        r.RoomId,
                        r.RoomNumber,
                        r.Floor,
                        r.Capacity,
                        r.MonthlyPrice,
                        r.RoomType,
                        Image = ImageStorageService.LoadImage(r.ImagePath),

                        OccupiedCount = occupied,
                        FreeCount = free,
                        OccupancyStatus = status
                    };
                }).ToList();

                RoomsList.ItemsSource = rooms;

                RoomCountText.Text =
                    $"Кількість кімнат: {rooms.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження кімнат:\n{ex.Message}");
            }
        }


        private void Back_Click(
            object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is AdminWindow admin)
                admin.NavigateTo(new DormitoriesView());
        }

        // Перегляд деталей кімнати
        private void RoomCard_Click(
            object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is int roomId)
            {
                var window = new RoomDetailsWindow(roomId)
                {
                    Owner = Window.GetWindow(this)
                };

                if (window.ShowDialog() == true)
                    _ = LoadRoomsAsync();
            }
        }

        // Редагування кімнати
        private async void EditRoom_Click(
            object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is int roomId)
            {
                var window = new RoomEditWindow(
                    roomId: roomId)
                {
                    Owner = Window.GetWindow(this)
                };

                if (window.ShowDialog() == true)
                    await LoadRoomsAsync();
            }
        }

        // Додавання кімнати
        private async void AddRoom_Click(
            object sender, RoutedEventArgs e)
        {
            var window = new RoomEditWindow(
                dormitoryId: _dormitoryId)
            {
                Owner = Window.GetWindow(this)
            };

            if (window.ShowDialog() == true)
                await LoadRoomsAsync();
        }
    }
}
