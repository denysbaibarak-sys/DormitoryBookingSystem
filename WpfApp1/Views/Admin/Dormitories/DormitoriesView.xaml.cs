using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using WpfApp1.Models;
using System.Windows;
using System.Windows.Controls;
using WpfApp1.Data;
using WpfApp1.Views.Admin;
using WpfApp1.Services;

namespace WpfApp1.Views.Admin.Dormitories
{
    public partial class DormitoriesView : UserControl
    {
        public DormitoriesView()
        {
            InitializeComponent();
            Loaded += DormitoriesView_Loaded;
        }

        private async void DormitoriesView_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadDormitoriesAsync();
        }
        private async void EditDormitory_Click(
    object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is int dormitoryId)
            {
                var window = new DormitoryEditWindow(dormitoryId)
                {
                    Owner = Window.GetWindow(this)
                };

                if (window.ShowDialog() == true)
                {
                    await LoadDormitoriesAsync();
                }
            }
        }
        private async Task LoadDormitoriesAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                var dormitories = await db.Dormitories
                    .AsNoTracking()
                    .Select(d => new DormitoryListItem
                    {
                        DormitoryId = d.DormitoryId,
                        Name = d.Name,
                        Address = d.Address,
                        TotalFloors = d.TotalFloors,

                        RoomCount = d.Rooms.Count(),

                        TotalCapacity = d.Rooms
                            .Select(r => (int?)r.Capacity)
                            .Sum() ?? 0,

                        ImagePath = d.ImagePath
                    })
                    .OrderBy(d => d.Name)
                    .ToListAsync();

                foreach (var dormitory in dormitories)
                {
                    dormitory.Image =
                        ImageStorageService.LoadImage(dormitory.ImagePath);
                }

                DormitoriesList.ItemsSource = dormitories;

                CountText.Text =
                    $"Зареєстровано гуртожитків: {dormitories.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження гуртожитків:\n{ex.Message}");
            }
        }

        private void DormitoryCard_Click(
            object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is int dormitoryId)
            {
                var roomsView = new DormitoryRoomsView(dormitoryId);

                var adminWindow = Window.GetWindow(this)
                    as AdminWindow;

                if (adminWindow != null)
                    adminWindow.MainContent.Content = roomsView;
            }
        }

        private async void AddDormitory_Click(
            object sender, RoutedEventArgs e)
        {
            var window = new DormitoryEditWindow
            {
                Owner = Window.GetWindow(this)
            };

            if (window.ShowDialog() == true)
                await LoadDormitoriesAsync();
        }
    }
}