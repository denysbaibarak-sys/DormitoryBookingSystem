
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfApp1.Models;
using WpfApp1.Services;
using WpfApp1.Views.Admin.Dormitories;
using System.Threading.Tasks;
using WpfApp1.Views.Student;

namespace WpfApp1.Views.Student
{

    public partial class StudentWindow : Window
    {
        private readonly User _user;
        private readonly StudentService _studentService = new();

        private List<DormitoryCatalogItem> _allDormitories = new();

        private DormitoryCatalogItem? _selectedDormitory;

        public StudentWindow(User user)
        {
            InitializeComponent();

            _user = user;

            WelcomeText.Text =
                $"Вітаємо, {_user.FirstName} {_user.LastName}!";

            Home_Click(this, new RoutedEventArgs());
        }

        private async Task ReloadDormitoriesAsync()
        {
            _allDormitories = await _studentService.GetDormitoriesAsync();

            LoadRoomTypeFilter();

            if (_selectedDormitory != null)
            {
                _selectedDormitory = _allDormitories.FirstOrDefault(
                    d => d.DormitoryId == _selectedDormitory.DormitoryId);

                if (_selectedDormitory == null)
                {
                    DormitoryRoomsGrid.Visibility = Visibility.Collapsed;
                    DormitoriesScroll.Visibility = Visibility.Visible;
                    BackToDormitoriesButton.Visibility = Visibility.Collapsed;
                    DisplayDormitories();
                    return;
                }

                DisplayRooms();
            }
            else
            {
                DisplayDormitories();
            }
        }

        private async void SubmitRoomApplication_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not RoomCatalogItem room)
            {
                return;
            }

            var applicationWindow = new StudentApplicationWindow(room)
            {
                Owner = this
            };

            if (applicationWindow.ShowDialog() != true)
                return;

            try
            {
                button.IsEnabled = false;

                var result = await _studentService.SubmitApplicationAsync(
                    _user.UserId,
                    room.RoomId,
                    applicationWindow.StartDate,
                    applicationWindow.EndDate);

                MessageBox.Show(
                    result.Message,
                    result.Success ? "Заявку надіслано" : "Заявку не надіслано",
                    MessageBoxButton.OK,
                    result.Success
                        ? MessageBoxImage.Information
                        : MessageBoxImage.Warning);

                if (result.Success)
                {
                    await ReloadDormitoriesAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка під час надсилання заявки:\n\n" + ex.Message,
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                button.IsEnabled = true;
            }
        }

        private void ShowSection(string title, string description)
        {
            RoomsSection.Visibility = Visibility.Collapsed;
            ApplicationsSection.Visibility = Visibility.Collapsed;
            BookingsSection.Visibility = Visibility.Collapsed;

            DefaultSection.Visibility = Visibility.Visible;
            DefaultContent.Visibility = Visibility.Collapsed;
            DefaultTextSection.Visibility = Visibility.Visible;

            SectionTitle.Text = title;
            SectionDescription.Text = description;
        }

        private void Home_Click(object sender, RoutedEventArgs e)
        {
            RoomsSection.Visibility = Visibility.Collapsed;
            ApplicationsSection.Visibility = Visibility.Collapsed;
            BookingsSection.Visibility = Visibility.Collapsed;

            DefaultSection.Visibility = Visibility.Visible;
            DefaultTextSection.Visibility = Visibility.Collapsed;
            DefaultContent.Visibility = Visibility.Visible;

            DefaultContent.Content = new HomeView();
        }
        private async void Rooms_Click(object sender, RoutedEventArgs e)
        {
            DefaultSection.Visibility = Visibility.Collapsed;
            RoomsSection.Visibility = Visibility.Visible;
            ApplicationsSection.Visibility = Visibility.Collapsed;
            BookingsSection.Visibility = Visibility.Collapsed;

            DormitoriesScroll.Visibility = Visibility.Visible;
            DormitoryRoomsGrid.Visibility = Visibility.Collapsed;

            RoomsPageTitle.Text = "Гуртожитки";
            RoomsPageDescription.Text =
                "Перегляд доступних гуртожитків та кімнат";

            BackToDormitoriesButton.Visibility = Visibility.Collapsed;

            SearchBox.Text = string.Empty;

            try
            {
                _allDormitories =
                    await _studentService.GetDormitoriesAsync();

                LoadRoomTypeFilter();

                DisplayDormitories();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося завантажити гуртожитки.\n\n" + ex.Message,
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        private void LoadRoomTypeFilter()
        {
            RoomTypeFilter.Items.Clear();
            RoomTypeFilter.Items.Add("Усі типи");

            var types = _allDormitories
                .SelectMany(d => d.AvailableRooms)
                .Select(r => r.RoomType)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct()
                .OrderBy(t => t);

            foreach (var type in types)
            {
                RoomTypeFilter.Items.Add(type);
            }

            RoomTypeFilter.SelectedIndex = 0;
        }
        private void DisplayDormitories()
        {
            string search = SearchBox.Text.Trim();

            string? selectedType =
                RoomTypeFilter.SelectedItem?.ToString();

            var filtered = _allDormitories
                .Where(d =>
                    d.Name.Contains(search,
                        StringComparison.OrdinalIgnoreCase) ||
                    d.Address.Contains(search,
                        StringComparison.OrdinalIgnoreCase))
                .Where(d =>
                    selectedType == null ||
                    selectedType == "Усі типи" ||
                    d.AvailableRooms.Any(r => r.RoomType == selectedType))
                .ToList();

            DormitoriesItemsControl.ItemsSource = filtered;
        }
        private void OpenDormitoryRooms_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not DormitoryCatalogItem dormitory)
                return;

            _selectedDormitory = dormitory;

            DormitoriesScroll.Visibility = Visibility.Collapsed;
            DormitoryRoomsGrid.Visibility = Visibility.Visible;

            BackToDormitoriesButton.Visibility = Visibility.Visible;

            RoomsPageTitle.Text = dormitory.Name;
            RoomsPageDescription.Text =
                $"{dormitory.Address} | Доступні кімнати";

            SearchBox.Text = string.Empty;

            DisplayRooms();
        }

        private void DisplayRooms()
        {
            if (_selectedDormitory == null)
                return;

            string search = SearchBox.Text.Trim();

            string? selectedType =
                RoomTypeFilter.SelectedItem?.ToString();

            var rooms = _selectedDormitory.AvailableRooms
                .Where(r =>
                    string.IsNullOrWhiteSpace(search) ||
                    r.RoomNumber.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase))
                .Where(r =>
                    string.IsNullOrWhiteSpace(selectedType) ||
                    selectedType == "Усі типи" ||
                    r.RoomType == selectedType)
                .ToList();

            RoomCardsItemsControl.ItemsSource = rooms;
        }
        private void BackToDormitories_Click(
            object sender,
            RoutedEventArgs e)
        {
            _selectedDormitory = null;

            DormitoryRoomsGrid.Visibility = Visibility.Collapsed;
            DormitoriesScroll.Visibility = Visibility.Visible;

            BackToDormitoriesButton.Visibility = Visibility.Collapsed;

            RoomsPageTitle.Text = "Гуртожитки";
            RoomsPageDescription.Text =
                "Перегляд доступних гуртожитків та кімнат";

            SearchBox.Text = string.Empty;

            DisplayDormitories();
        }

        private void SearchBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            if (_selectedDormitory == null)
                DisplayDormitories();
            else
                DisplayRooms();
        }

        private void RoomTypeFilter_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (_selectedDormitory == null)
                DisplayDormitories();
            else
                DisplayRooms();
        }

        private void Applications_Click(object sender, RoutedEventArgs e)
        {
            DefaultSection.Visibility = Visibility.Collapsed;
            RoomsSection.Visibility = Visibility.Collapsed;
            ApplicationsSection.Visibility = Visibility.Visible;
            BookingsSection.Visibility = Visibility.Collapsed;

            ApplicationsContent.Content =
                new StudentApplicationsView(_user.UserId);
        }


        private void Bookings_Click(object sender, RoutedEventArgs e)
        {
            DefaultSection.Visibility = Visibility.Collapsed;
            RoomsSection.Visibility = Visibility.Collapsed;
            ApplicationsSection.Visibility = Visibility.Collapsed;
            BookingsSection.Visibility = Visibility.Visible;

            BookingsContent.Content =
                new StudentBookingsView(_user.UserId);
        }


        private void Profile_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(
                "Мій профіль",
                $"Ім'я: {_user.FirstName}\n" +
                $"Прізвище: {_user.LastName}\n" +
                $"По батькові: {_user.MiddleName}\n" +
                $"Електронна пошта: {_user.Email}\n" +
                $"Телефон: {_user.Phone}\n" +
                $"Логін: {_user.Username}");
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Ви дійсно хочете вийти?",
                "Підтвердження",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                Close();
            }
        }
    }
}
