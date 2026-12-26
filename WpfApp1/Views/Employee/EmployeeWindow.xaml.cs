
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfApp1.Models;

namespace WpfApp1.Views.Employee
{
    public partial class EmployeeWindow : Window
    {
        private readonly User _user;

        public EmployeeWindow(User user)
        {
            InitializeComponent();

            _user = user;

            WelcomeText.Text =
                $"Вітаємо, {_user.FirstName} {_user.LastName}!";

            MainContent.Content = new HomeView();
        }

        private void ShowSection(string title, string description)
        {
            var stackPanel = new StackPanel();

            stackPanel.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 23,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(36, 50, 71)),
                Margin = new Thickness(0, 0, 0, 15)
            });

            stackPanel.Children.Add(new TextBlock
            {
                Text = description,
                FontSize = 15,
                Foreground = Brushes.Gray,
                TextWrapping = TextWrapping.Wrap
            });

            MainContent.Content = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(25),
                Child = stackPanel
            };
        }

        private void Home_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new HomeView();
        }

        private void Applications_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new EmployeeApplicationsView();
        }

        private void Rooms_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new EmployeeRoomsView();
        }

        private void Residents_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new EmployeeResidentsView();
        }

        private void Accommodation_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new EmployeeAccommodationView();
        }

        private void Profile_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(
                "Мій профіль",
                $"Ім'я: {_user.FirstName}\n" +
                $"Прізвище: {_user.LastName}\n" +
                $"Електронна пошта: {_user.Email}\n" +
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
