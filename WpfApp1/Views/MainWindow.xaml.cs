
using System.Windows;
using WpfApp1.Models;

namespace WpfApp1.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(User user)
        {
            InitializeComponent();

            WelcomeTextBlock.Text =
                $"Вітаємо, {user.FirstName} {user.LastName}!";

            RoleTextBlock.Text =
                $"Роль: {user.Role.RoleName}";
        }
    }
}
