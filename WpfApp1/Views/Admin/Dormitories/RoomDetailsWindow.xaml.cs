
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using WpfApp1.Data;

namespace WpfApp1.Views.Admin.Dormitories
{
    public partial class RoomDetailsWindow : Window
    {
        private readonly int _roomId;

        public RoomDetailsWindow(int roomId)
        {
            InitializeComponent();

            _roomId = roomId;

            Loaded += RoomDetailsWindow_Loaded;
        }

        private async void RoomDetailsWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadRoomAsync();
        }

        private async Task LoadRoomAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                var room = await db.Rooms
                    .AsNoTracking()
                    .Include(r => r.Dormitory)
                    .FirstOrDefaultAsync(r => r.RoomId == _roomId);

                if (room == null)
                {
                    MessageBox.Show("Кімнату не знайдено.");
                    Close();
                    return;
                }

                // Основна інформація
                TitleText.Text = $"Кімната №{room.RoomNumber}";

                DormitoryText.Text =
                    room.Dormitory?.Name ?? "Гуртожиток не визначено";

                RoomNumberBox.Text = room.RoomNumber;
                FloorBox.Text = room.Floor.ToString();
                CapacityBox.Text = room.Capacity.ToString();
                RoomTypeBox.Text = room.RoomType;
                PriceBox.Text = room.MonthlyPrice.ToString("N2");
                DescriptionBox.Text = room.Description ?? "";

                // Підрахунок фактично заселених студентів
                // BookingId більше не використовується для визначення кімнати
                int occupiedCount = await db.Residents
    .CountAsync(r =>
        r.RoomId == _roomId &&
        r.Status == "Living" &&
        r.CheckInDate <= DateTime.Today &&
        r.CheckOutDate == null);

                int freeCount = Math.Max(
                    0, room.Capacity - occupiedCount);

                OccupancyText.Text =
                    $"{occupiedCount} / {room.Capacity} місць";

                FreePlacesText.Text =
                    $"Вільних місць: {freeCount}";

                if (occupiedCount == 0)
                {
                    OccupancyStatusText.Text = "Вільна";
                    OccupancyStatusText.Foreground =
                        System.Windows.Media.Brushes.Green;
                }
                else if (occupiedCount < room.Capacity)
                {
                    OccupancyStatusText.Text = "Частково заселена";
                    OccupancyStatusText.Foreground =
                        System.Windows.Media.Brushes.DarkOrange;
                }
                else
                {
                    OccupancyStatusText.Text = "Повністю заселена";
                    OccupancyStatusText.Foreground =
                        System.Windows.Media.Brushes.Red;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження кімнати:\n{ex.Message}");
            }
        }

        // Керування мешканцями
        private async void ManageResidents_Click(
            object sender, RoutedEventArgs e)
        {
            var window = new RoomResidentsWindow(_roomId)
            {
                Owner = this
            };

            if (window.ShowDialog() == true)
            {
                await LoadRoomAsync();
            }
        }

        // Редагування кімнати
        private async void Edit_Click(
            object sender, RoutedEventArgs e)
        {
            var window = new RoomEditWindow(roomId: _roomId)
            {
                Owner = this
            };

            if (window.ShowDialog() == true)
            {
                await LoadRoomAsync();
                DialogResult = true;
            }
        }

        private void Close_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
