
using System;
using System.Windows;
using System.Windows.Controls;
using WpfApp1.Services;

namespace WpfApp1.Views.Student
{
    public partial class StudentBookingsView : UserControl
    {
        private readonly int _userId;
        private readonly StudentService _studentService = new();

        public StudentBookingsView(int userId)
        {
            InitializeComponent();

            _userId = userId;

            Loaded += StudentBookingsView_Loaded;
        }

        private async void StudentBookingsView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                var bookings =
                    await _studentService.GetStudentBookingsAsync(_userId);

                BookingsItemsControl.ItemsSource = bookings;

                EmptyState.Visibility = bookings.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не вдалося завантажити бронювання: {ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
