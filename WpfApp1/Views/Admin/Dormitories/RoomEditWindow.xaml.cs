
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using WpfApp1.Data;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.Views.Admin.Dormitories
{
    public partial class RoomEditWindow : Window
    {
        private readonly int? _roomId;
        private readonly int? _dormitoryId;

        // Шлях до вже збереженої фотографії
        private string? _imagePath;

        // Шлях до нової фотографії, вибраної користувачем
        private string? _selectedImageSourcePath;

        public RoomEditWindow(
            int? roomId = null,
            int? dormitoryId = null)
        {
            InitializeComponent();

            _roomId = roomId;
            _dormitoryId = dormitoryId;

            if (_roomId.HasValue)
                WindowTitle.Text = "Редагування кімнати";

            Loaded += RoomEditWindow_Loaded;
        }

        private async void RoomEditWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            if (_roomId.HasValue)
                await LoadRoomAsync();
        }

        // Завантаження інформації про кімнату
        private async Task LoadRoomAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                var room = await db.Rooms
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        r => r.RoomId == _roomId);

                if (room == null)
                {
                    MessageBox.Show("Кімнату не знайдено.");
                    Close();
                    return;
                }

                RoomNumberBox.Text = room.RoomNumber;
                FloorBox.Text = room.Floor.ToString();
                CapacityBox.Text = room.Capacity.ToString();
                PriceBox.Text = room.MonthlyPrice.ToString();

                DescriptionBox.Text = room.Description ?? "";

                var typeItem = RoomTypeComboBox.Items
                    .OfType<ComboBoxItem>()
                    .FirstOrDefault(i =>
                        i.Content?.ToString() == room.RoomType);

                if (typeItem != null)
                    RoomTypeComboBox.SelectedItem = typeItem;

                // Завантажуємо шлях до поточної фотографії
                _imagePath = room.ImagePath;

                // Відображаємо фотографію
                RoomImagePreview.Source =
                    ImageStorageService.LoadImage(_imagePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження кімнати:\n{ex.Message}");
            }
        }

        // Вибір фотографії
        private void SelectImage_Click(
            object sender, RoutedEventArgs e)
        {
            string? selectedPath =
                ImageStorageService.SelectImage();

            if (string.IsNullOrWhiteSpace(selectedPath))
                return;

            _selectedImageSourcePath = selectedPath;

            RoomImagePreview.Source =
                ImageStorageService.LoadImage(selectedPath);
        }

        // Видалення фотографії
        private void RemoveImage_Click(
            object sender, RoutedEventArgs e)
        {
            _imagePath = null;
            _selectedImageSourcePath = null;

            RoomImagePreview.Source = null;
        }

        // Збереження кімнати
        private async void Save_Click(
            object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(RoomNumberBox.Text))
            {
                MessageBox.Show("Введіть номер кімнати.");
                return;
            }

            if (!int.TryParse(FloorBox.Text, out int floor) ||
                floor <= 0)
            {
                MessageBox.Show("Введіть коректний поверх.");
                return;
            }

            if (!int.TryParse(CapacityBox.Text, out int capacity) ||
                capacity <= 0)
            {
                MessageBox.Show("Введіть коректну місткість.");
                return;
            }

            if (!decimal.TryParse(PriceBox.Text, out decimal price) ||
                price < 0)
            {
                MessageBox.Show("Введіть коректну вартість.");
                return;
            }

            string roomType =
                (RoomTypeComboBox.SelectedItem as ComboBoxItem)?
                .Content?.ToString() ?? "Звичайна";

            try
            {
                using var db = new ApplicationDbContext();

                Room room;

                if (_roomId.HasValue)
                {
                    room = await db.Rooms
                        .FirstOrDefaultAsync(
                            r => r.RoomId == _roomId);

                    if (room == null)
                    {
                        MessageBox.Show("Кімнату не знайдено.");
                        return;
                    }
                }
                else
                {
                    if (!_dormitoryId.HasValue)
                    {
                        MessageBox.Show(
                            "Не визначено гуртожиток.");
                        return;
                    }

                    room = new Room
                    {
                        DormitoryId = _dormitoryId.Value
                    };

                    db.Rooms.Add(room);
                }

                // Перевірка унікальності номера кімнати
                int dormitoryId = room.DormitoryId;

                bool numberExists = await db.Rooms.AnyAsync(r =>
                    r.DormitoryId == dormitoryId &&
                    r.RoomNumber == RoomNumberBox.Text.Trim() &&
                    r.RoomId != room.RoomId);

                if (numberExists)
                {
                    MessageBox.Show(
                        "Кімната з таким номером уже існує.");
                    return;
                }

                var dormitory = await db.Dormitories
                    .FirstOrDefaultAsync(
                        d => d.DormitoryId == dormitoryId);

                if (dormitory == null)
                {
                    MessageBox.Show("Гуртожиток не знайдено.");
                    return;
                }

                if (floor > dormitory.TotalFloors)
                {
                    MessageBox.Show(
                        "Вказаний поверх перевищує кількість поверхів гуртожитку.");
                    return;
                }

                // Основні дані кімнати
                room.RoomNumber = RoomNumberBox.Text.Trim();
                room.Floor = floor;
                room.Capacity = capacity;
                room.RoomType = roomType;
                room.MonthlyPrice = price;

                room.Description =
                    string.IsNullOrWhiteSpace(DescriptionBox.Text)
                    ? null : DescriptionBox.Text.Trim();

                // Якщо вибрано нову фотографію,
                // копіюємо її до сховища зображень.
                if (!string.IsNullOrWhiteSpace(
                    _selectedImageSourcePath))
                {
                    _imagePath = ImageStorageService.SaveImage(
                        _selectedImageSourcePath,
                        "Rooms");
                }

                // Зберігаємо шлях до фотографії
                room.ImagePath = _imagePath;

                await db.SaveChangesAsync();

                MessageBox.Show("Дані кімнати збережено.");

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка збереження кімнати:\n{ex.Message}");
            }
        }

        private void Cancel_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
