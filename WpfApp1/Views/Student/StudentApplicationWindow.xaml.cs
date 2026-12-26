
using System;
using System.Windows;
using WpfApp1.Services;

namespace WpfApp1.Views.Student
{
    public partial class StudentApplicationWindow : Window
    {
        public DateTime StartDate { get; private set; }

        public DateTime EndDate { get; private set; }

        public StudentApplicationWindow(RoomCatalogItem room)
        {
            InitializeComponent();

            RoomInfoText.Text =
                $"Гуртожиток: {room.DormitoryName}\n" +
                $"Кімната: № {room.RoomNumber}\n" +
                $"Вільних місць: {room.FreePlaces}\n" +
                $"Вартість: {room.MonthlyPrice:N2} грн/місяць";

            StartDatePicker.DisplayDateStart = DateTime.Today;
            StartDatePicker.SelectedDate = DateTime.Today;

            EndDatePicker.DisplayDateStart = DateTime.Today.AddDays(1);
            EndDatePicker.SelectedDate = DateTime.Today.AddMonths(1);
        }

        private void Submit_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = string.Empty;

            if (StartDatePicker.SelectedDate == null ||
                EndDatePicker.SelectedDate == null)
            {
                ErrorText.Text = "Оберіть обидві дати.";
                return;
            }

            DateTime start = StartDatePicker.SelectedDate.Value.Date;
            DateTime end = EndDatePicker.SelectedDate.Value.Date;

            if (start < DateTime.Today)
            {
                ErrorText.Text =
                    "Дата заселення не може бути в минулому.";
                return;
            }

            if (end <= start)
            {
                ErrorText.Text =
                    "Дата виселення повинна бути пізніше дати заселення.";
                return;
            }

            StartDate = start;
            EndDate = end;

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
