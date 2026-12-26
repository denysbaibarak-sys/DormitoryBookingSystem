
using System;
using System.Text.RegularExpressions;
using System.Windows;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.Views
{
    public partial class RegisterWindow : Window
    {
        private readonly AuthService _authService = new AuthService();

        public RegisterWindow()
        {
            InitializeComponent();
        }

        private bool IsUkrainianName(string value)
        {
            return Regex.IsMatch(
                value,
                @"^[АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя]+(?:['’ʼ-][АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя]+| [АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя]+)*$"
            );
        }

        private bool IsUkrainianPhone(string value)
        {
            return Regex.IsMatch(value, @"^380\d{9}$");
        }

        private async void RegisterButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string firstName = FirstNameBox.Text.Trim();
            string lastName = LastNameBox.Text.Trim();
            string middleName = MiddleNameBox.Text.Trim();
            string email = EmailBox.Text.Trim();
            string phone = PhoneBox.Text.Trim();
            string username = UsernameBox.Text.Trim();

            string studentCardNumber = StudentCardNumberBox.Text.Trim();
            string groupName = GroupNameBox.Text.Trim();
            string faculty = FacultyBox.Text.Trim();

            string password = PasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;

            // Перевірка обов'язкових полів
            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(phone) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(studentCardNumber) ||
                string.IsNullOrWhiteSpace(groupName) ||
                string.IsNullOrWhiteSpace(faculty))
            {
                MessageBox.Show(
                    "Заповніть усі обов'язкові поля.",
                    "Перевірка даних",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Перевірка імені
            if (!IsUkrainianName(firstName))
            {
                MessageBox.Show(
                    "Ім'я повинно містити тільки українські літери.",
                    "Помилка введення",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                FirstNameBox.Focus();
                return;
            }

            // Перевірка прізвища
            if (!IsUkrainianName(lastName))
            {
                MessageBox.Show(
                    "Прізвище повинно містити тільки українські літери.",
                    "Помилка введення",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                LastNameBox.Focus();
                return;
            }

            // Перевірка по батькові (необов'язкове поле)
            if (!string.IsNullOrWhiteSpace(middleName) &&
                !IsUkrainianName(middleName))
            {
                MessageBox.Show(
                    "По батькові повинно містити тільки українські літери.",
                    "Помилка введення",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                MiddleNameBox.Focus();
                return;
            }

            // Перевірка номера телефону
            if (!IsUkrainianPhone(phone))
            {
                MessageBox.Show(
                    "Номер телефону повинен бути у форматі 380XXXXXXXXX.",
                    "Помилка введення",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                PhoneBox.Focus();
                return;
            }

            // Перевірка електронної пошти
            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                MessageBox.Show("Введіть коректну адресу електронної пошти.");
                EmailBox.Focus();
                return;
            }

            // Перевірка пароля
            if (password.Length < 8)
            {
                MessageBox.Show("Пароль повинен містити щонайменше 8 символів.");
                PasswordBox.Focus();
                return;
            }

            if (password != confirmPassword)
            {
                MessageBox.Show("Паролі не співпадають.");
                ConfirmPasswordBox.Focus();
                return;
            }

            var user = new User
            {
                FirstName = firstName,
                LastName = lastName,
                MiddleName = string.IsNullOrWhiteSpace(middleName)
                    ? null : middleName,
                Email = email,
                Phone = phone,
                Username = username
            };

            var student = new WpfApp1.Models.Student
            {
                StudentCardNumber = studentCardNumber,
                GroupName = groupName,
                Faculty = faculty
            };

            try
            {
                var result = await _authService.RegisterAsync(
                    user,
                    student,
                    password);

                MessageBox.Show(
                    result.Message,
                    "Реєстрація",
                    MessageBoxButton.OK,
                    result.Success
                        ? MessageBoxImage.Information
                        : MessageBoxImage.Warning);

                if (result.Success)
                {
                    LoginWindow loginWindow = new LoginWindow();
                    loginWindow.Show();
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка реєстрації: " + ex.Message,
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }
    }
}
