using System;
using System.Windows;
using System.Windows.Controls;
using WpfApp1.Services;

namespace WpfApp1.Views.Student
{
    public partial class StudentApplicationsView : UserControl
    {
        private readonly int _userId;
        private readonly StudentService _studentService = new();

        public StudentApplicationsView(int userId)
        {
            InitializeComponent();
            _userId = userId;
            Loaded += StudentApplicationsView_Loaded;
        }

        private async void StudentApplicationsView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                ApplicationsGrid.ItemsSource =
                    await _studentService.GetStudentApplicationsAsync(_userId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не вдалося завантажити заявки: {ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}