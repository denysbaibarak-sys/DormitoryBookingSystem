using System.Windows;
using WpfApp1.Models;
using WpfApp1.Services;
using WpfApp1.Views.Student;
using WpfApp1.Views.Admin;
using WpfApp1.Views.Employee;


namespace WpfApp1.Views
{
    public partial class LoginWindow : Window
    {
        private readonly AuthService _authService = new AuthService();

        public LoginWindow()
        {
            InitializeComponent();
        }

        private async void LoginButton_Click(
    object sender,
    RoutedEventArgs e)
        {
            string username = UsernameBox.Text.Trim();
            string password = PasswordBox.Password;

            User? user = await _authService.LoginAsync(
                username, password);

            if (user == null)
            {
                MessageBox.Show(
                    "Неправильний логін або пароль.",
                    "Помилка авторизації",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            Window? window = user.Role?.RoleName switch
            {
                "Student" => new StudentWindow(user),

                "Employee" => new EmployeeWindow(user),

                "Administrator" => new AdminWindow(user),

                _ => null
            };

            if (window == null)
            {
                MessageBox.Show("Не вдалося визначити роль користувача.");
                return;
            }

            window.Show();
            Close();
        }

        private void RegisterButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            RegisterWindow registerWindow = new RegisterWindow();
            registerWindow.Show();
            Close();
        }
    }
}
