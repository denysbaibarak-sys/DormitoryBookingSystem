using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using WpfApp1.Data;
using WpfApp1.Models;

namespace WpfApp1.Views.Admin
{
    public partial class UsersView : UserControl
    {
        private readonly ApplicationDbContext _db;
        private readonly User _currentAdmin;
        private async void UsersView_IsVisibleChanged(
    object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible)
            {
                await LoadUsersAsync();
            }
        }
        public UsersView(User currentAdmin)
        {
            InitializeComponent();

            _currentAdmin = currentAdmin;
            _db = new ApplicationDbContext();

            Loaded += UsersView_Loaded;
            IsVisibleChanged += UsersView_IsVisibleChanged;
        }

        private async void UsersView_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadUsersAsync();
        }

        // Завантаження користувачів із бази даних
        private async Task LoadUsersAsync()
        {
            try
            {
                using var db = new ApplicationDbContext();

                var users = await db.Users
                    .AsNoTracking()
                    .Include(u => u.Role)
                    .OrderBy(u => u.LastName)
                    .ThenBy(u => u.FirstName)
                    .ToListAsync();

                var displayUsers = users.Select(u => new UserListItem
                {
                    UserId = u.UserId,
                    FullName = $"{u.FirstName} {u.LastName}",
                    Username = u.Username,
                    RoleName = u.Role != null
                        ? u.Role.RoleName
                        : "Не визначена",
                    Status = u.IsActive ? "Активний" : "Неактивний"
                }).ToList();

                UsersList.ItemsSource = null;
                UsersList.ItemsSource = displayUsers;

                CountText.Text = $"Усього користувачів: {displayUsers.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка завантаження користувачів:\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Відкриття картки вибраного користувача
        private async void DetailsButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not UserListItem selectedUser)
                return;

            var window = new UserDetailsWindow(
                selectedUser.UserId,
                _currentAdmin.UserId);

            window.Owner = Window.GetWindow(this);
            window.ShowDialog();

            // Примусово оновлюємо список після закриття вікна
            await LoadUsersAsync();
        }

        public class UserListItem
        {
            public int UserId { get; set; }
            public string FullName { get; set; } = "";
            public string Username { get; set; } = "";
            public string RoleName { get; set; } = "";
            public string Status { get; set; } = "";
        }
    }
}