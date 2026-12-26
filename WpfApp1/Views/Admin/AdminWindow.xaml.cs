using System.Windows;
using System.Windows.Controls;
using WpfApp1.Models;
using WpfApp1.Views.Admin.Dormitories;

namespace WpfApp1.Views.Admin
{
    public partial class AdminWindow : Window
    {
        private readonly User _currentAdmin;
        public void NavigateTo(UserControl view)
        {
            MainContent.Content = view;
        }

        public AdminWindow(User user)
        {
            InitializeComponent();

            _currentAdmin = user;

            WelcomeText.Text =
                $"Вітаємо, {_currentAdmin.FirstName} {_currentAdmin.LastName}!";

            NavigateTo(new HomeView());
        }

        private void ShowSection(string title, string description)
        {
            MainContent.Content = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = title,
                        FontSize = 23,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = System.Windows.Media.Brushes.DarkSlateGray,
                        Margin = new Thickness(0, 0, 0, 15)
                    },

                    new TextBlock
                    {
                        Text = description,
                        FontSize = 15,
                        Foreground = System.Windows.Media.Brushes.Gray,
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            };
        }

        private void Home_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo(new HomeView());
        }

        private void Users_Click(object sender, RoutedEventArgs e)
        {
            var usersView = new UsersView(_currentAdmin);

            MainContent.Content = usersView;
        }

        private void Dormitories_Click(
    object sender,
    RoutedEventArgs e)
        {
            MainContent.Content = new DormitoriesView();
        }

        private void Statistics_Click(
    object sender, RoutedEventArgs e)
        {
            var window = new StatisticsReportsWindow
            {
                Owner = this
            };

            window.ShowDialog();
        }

        private void Profile_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(
                "Мій профіль",
                $"Ім'я: {_currentAdmin.FirstName}\n" +
                $"Прізвище: {_currentAdmin.LastName}\n" +
                $"Електронна пошта: {_currentAdmin.Email}\n" +
                $"Логін: {_currentAdmin.Username}");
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