
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using System.Windows;
using WpfApp1.Data;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.Views.Admin.Dormitories
{
    public partial class DormitoryEditWindow : Window
    {
        private readonly int? _dormitoryId;

        // Шлях до фотографії гуртожитку
        private string? _imagePath;

        public DormitoryEditWindow(int? dormitoryId = null)
        {
            InitializeComponent();

            _dormitoryId = dormitoryId;

            if (_dormitoryId.HasValue)
                WindowTitle.Text = "Редагування гуртожитку";

            Loaded += DormitoryEditWindow_Loaded;
        }

        private async void DormitoryEditWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            if (_dormitoryId.HasValue)
                await LoadDormitoryAsync();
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
                Close();
                return;
            }

            NameBox.Text = dormitory.Name;
            AddressBox.Text = dormitory.Address;
            FloorsBox.Text = dormitory.TotalFloors.ToString();
            PhoneBox.Text = dormitory.Phone ?? "";
            DescriptionBox.Text = dormitory.Description ?? "";

            // Завантаження збереженої фотографії
            _imagePath = dormitory.ImagePath;

            DormitoryImagePreview.Source =
                ImageStorageService.LoadImage(_imagePath);
        }

        // Вибір та збереження фотографії
        private void SelectImage_Click(
            object sender, RoutedEventArgs e)
        {
            string? selectedPath =
                ImageStorageService.SelectImage();

            if (selectedPath == null)
                return;

            try
            {
                _imagePath = ImageStorageService.SaveImage(
                    selectedPath,
                    "Dormitories");

                DormitoryImagePreview.Source =
                    ImageStorageService.LoadImage(_imagePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження фотографії:\n{ex.Message}");
            }
        }

        // Видалення фотографії з гуртожитку
        private void RemoveImage_Click(
            object sender, RoutedEventArgs e)
        {
            _imagePath = null;
            DormitoryImagePreview.Source = null;
        }

        private async void Save_Click(
            object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text) ||
                string.IsNullOrWhiteSpace(AddressBox.Text))
            {
                MessageBox.Show("Заповніть назву та адресу.");
                return;
            }

            if (!int.TryParse(FloorsBox.Text, out int floors) ||
                floors <= 0)
            {
                MessageBox.Show(
                    "Кількість поверхів повинна бути додатним числом.");
                return;
            }

            try
            {
                using var db = new ApplicationDbContext();

                Dormitory dormitory;

                if (_dormitoryId.HasValue)
                {
                    dormitory = await db.Dormitories
                        .FirstOrDefaultAsync(
                            d => d.DormitoryId == _dormitoryId);

                    if (dormitory == null)
                    {
                        MessageBox.Show("Гуртожиток не знайдено.");
                        return;
                    }
                }
                else
                {
                    dormitory = new Dormitory();
                    db.Dormitories.Add(dormitory);
                }

                dormitory.Name = NameBox.Text.Trim();
                dormitory.Address = AddressBox.Text.Trim();
                dormitory.TotalFloors = floors;

                dormitory.Phone =
                    string.IsNullOrWhiteSpace(PhoneBox.Text)
                    ? null : PhoneBox.Text.Trim();

                dormitory.Description =
                    string.IsNullOrWhiteSpace(DescriptionBox.Text)
                    ? null : DescriptionBox.Text.Trim();

                // Збереження шляху до фотографії
                dormitory.ImagePath = _imagePath;

                await db.SaveChangesAsync();

                MessageBox.Show("Дані гуртожитку збережено.");

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка збереження:\n{ex.Message}");
            }
        }

        private void Cancel_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
