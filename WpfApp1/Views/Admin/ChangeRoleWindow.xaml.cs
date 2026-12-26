
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using WpfApp1.Data;
using WpfApp1.Models;

namespace WpfApp1.Views.Admin
{
    public partial class ChangeRoleWindow : Window
    {
        private readonly ApplicationDbContext _db;
        private readonly int _targetUserId;
        private readonly int _adminUserId;

        public ChangeRoleWindow(int targetUserId, int adminUserId)
        {
            InitializeComponent();

            _db = new ApplicationDbContext();

            _targetUserId = targetUserId;
            _adminUserId = adminUserId;

            Loaded += ChangeRoleWindow_Loaded;
        }

        private async void ChangeRoleWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            var roles = await _db.Roles
                .OrderBy(r => r.RoleId)
                .ToListAsync();

            RoleComboBox.ItemsSource = roles;

            var user = await _db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserId == _targetUserId);

            if (user == null)
            {
                MessageBox.Show("Користувача не знайдено.");
                Close();
                return;
            }

            RoleComboBox.SelectedValue = user.RoleId;
        }

        private void RoleComboBox_SelectionChanged(
    object sender, SelectionChangedEventArgs e)
        {
            PasswordPanel.Visibility = Visibility.Visible;
            AdminPasswordBox.Clear();
        }

        private async void Save_Click(
            object sender, RoutedEventArgs e)
        {
            if (RoleComboBox.SelectedItem is not Role selectedRole)
            {
                MessageBox.Show("Оберіть роль користувача.");
                return;
            }

            var targetUser = await _db.Users
                .FirstOrDefaultAsync(u => u.UserId == _targetUserId);

            if (targetUser == null)
            {
                MessageBox.Show("Користувача не знайдено.");
                return;
            }

            // Забороняємо змінювати власну роль через цю форму.
            if (_targetUserId == _adminUserId)
            {
                MessageBox.Show(
                    "Ви не можете змінити власну роль.",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Пароль адміністратора обов'язковий для будь-якої зміни ролі
            string password = AdminPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введіть пароль адміністратора.");
                return;
            }

            // Отримуємо актуальні дані адміністратора з БД
            var admin = await _db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserId == _adminUserId);

            if (admin == null ||
                !admin.IsActive ||
                admin.Role?.RoleName != "Administrator")
            {
                MessageBox.Show(
                    "Підтвердження доступне лише активному адміністратору.");
                return;
            }

            // Перевіряємо пароль через BCrypt
            bool passwordValid = BCrypt.Net.BCrypt.Verify(
                password,
                admin.PasswordHash);

            if (!passwordValid)
            {
                MessageBox.Show(
                    "Неправильний пароль адміністратора.",
                    "Помилка підтвердження",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                AdminPasswordBox.Clear();
                return;
            }

            targetUser.RoleId = selectedRole.RoleId;

            await _db.SaveChangesAsync();

            MessageBox.Show(
                $"Роль користувача успішно змінено на «{selectedRole.RoleName}».",
                "Успішно",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        protected override void OnClosed(System.EventArgs e)
        {
            _db.Dispose();
            base.OnClosed(e);
        }
    }
}
