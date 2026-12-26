
using Microsoft.EntityFrameworkCore;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using WpfApp1.Data;
using WpfApp1.Models;

namespace WpfApp1.Views.Admin
{
    public partial class UserDetailsWindow : Window
    {
        private readonly int _userId;
        private readonly int _adminUserId;
        private readonly ApplicationDbContext _db;

        private User? _user;
        private bool _isEditing = false;

        public UserDetailsWindow(int userId, int adminUserId)
        {
            InitializeComponent();

            _userId = userId;
            _adminUserId = adminUserId;

            _db = new ApplicationDbContext();

            Loaded += UserDetailsWindow_Loaded;
        }

        // Завантаження даних після відкриття
        private async void UserDetailsWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            await LoadUserAsync();
        }

        // ==========================================
        // ЗМІНА РОЛІ
        // ==========================================

        private async void ChangeRole_Click(
            object sender, RoutedEventArgs e)
        {
            var window = new ChangeRoleWindow(
                _userId,
                _adminUserId)
            {
                Owner = this
            };

            if (window.ShowDialog() == true)
            {
                await LoadUserAsync();
            }
        }

        // ==========================================
        // ЗАВАНТАЖЕННЯ КОРИСТУВАЧА
        // ==========================================

        private async Task LoadUserAsync()
        {
            try
            {
                _user = await _db.Users
                    .Include(u => u.Role)
                    .Include(u => u.Student)
                    .FirstOrDefaultAsync(u => u.UserId == _userId);

                if (_user == null)
                {
                    MessageBox.Show(
                        "Користувача не знайдено.",
                        "Помилка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    DialogResult = true;
                    return;
                }

                DisplayUserData();
                SetEditing(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка завантаження користувача:\n" +
                    ex.GetBaseException().Message);
            }
        }

        // ==========================================
        // ВІДОБРАЖЕННЯ ДАНИХ
        // ==========================================

        private void DisplayUserData()
        {
            if (_user == null)
                return;

            FullNameText.Text =
                $"{_user.FirstName} {_user.LastName}";

            RoleText.Text =
                "Роль: " + (_user.Role?.RoleName ?? "Не визначена");

            FirstNameBox.Text = _user.FirstName;
            LastNameBox.Text = _user.LastName;
            MiddleNameBox.Text = _user.MiddleName ?? "";

            EmailBox.Text = _user.Email;
            PhoneBox.Text = _user.Phone ?? "";
            UsernameBox.Text = _user.Username;

            IsActiveCheckBox.IsChecked = _user.IsActive;

            if (_user.Student != null)
            {
                StudentCardBox.Text =
                    _user.Student.StudentCardNumber;

                FacultyBox.Text =
                    _user.Student.Faculty;

                GroupBox.Text =
                    _user.Student.GroupName;

                StudentInfoMessage.Text = "";
            }
            else
            {
                StudentCardBox.Text = "";
                FacultyBox.Text = "";
                GroupBox.Text = "";

                if (_user.Role?.RoleName == "Student")
                {
                    StudentInfoMessage.Text =
                        "Профіль студента ще не створено. " +
                        "Під час збереження навчальної інформації " +
                        "він буде створений автоматично.";
                }
                else
                {
                    StudentInfoMessage.Text =
                        "Для цього користувача не створено профіль студента.";
                }
            }
        }

        // ==========================================
        // РЕЖИМ РЕДАГУВАННЯ
        // ==========================================

        private void EditButton_Click(
            object sender, RoutedEventArgs e)
        {
            SetEditing(true);
        }

        private void SetEditing(bool editing)
        {
            _isEditing = editing;

            FirstNameBox.IsReadOnly = !editing;
            LastNameBox.IsReadOnly = !editing;
            MiddleNameBox.IsReadOnly = !editing;
            EmailBox.IsReadOnly = !editing;
            PhoneBox.IsReadOnly = !editing;

            // Нікнейм також дозволено редагувати
            UsernameBox.IsReadOnly = !editing;

            bool canEditStudentInfo =
                _user?.Student != null ||
                _user?.Role?.RoleName == "Student";

            StudentCardBox.IsReadOnly =
                !editing || !canEditStudentInfo;

            FacultyBox.IsReadOnly =
                !editing || !canEditStudentInfo;

            GroupBox.IsReadOnly =
                !editing || !canEditStudentInfo;

            IsActiveCheckBox.IsEnabled = editing;

            EditButton.IsEnabled = !editing;
            SaveButton.IsEnabled = editing;
        }

        // ==========================================
        // ЗБЕРЕЖЕННЯ ЗМІН
        // ==========================================

        private async void SaveButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_user == null)
                return;

            string firstName = FirstNameBox.Text.Trim();
            string lastName = LastNameBox.Text.Trim();
            string email = EmailBox.Text.Trim();
            string username = UsernameBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show(
                    "Заповніть ім'я, прізвище, email та нікнейм.");

                return;
            }

            bool isStudent =
                _user.Student != null ||
                _user.Role?.RoleName == "Student";

            string cardNumber = StudentCardBox.Text.Trim();
            string faculty = FacultyBox.Text.Trim();
            string groupName = GroupBox.Text.Trim();

            if (isStudent &&
                (string.IsNullOrWhiteSpace(cardNumber) ||
                 string.IsNullOrWhiteSpace(faculty) ||
                 string.IsNullOrWhiteSpace(groupName)))
            {
                MessageBox.Show(
                    "Для студента необхідно заповнити " +
                    "номер студентського квитка, факультет і групу.");

                return;
            }

            try
            {
                // Перевірка унікальності нікнейма
                bool usernameExists = await _db.Users.AnyAsync(u =>
                    u.Username == username &&
                    u.UserId != _userId);

                if (usernameExists)
                {
                    MessageBox.Show(
                        "Користувач із таким нікнеймом уже існує.");

                    return;
                }

                // Перевірка унікальності студентського квитка
                if (isStudent)
                {
                    bool cardExists = await _db.Students.AnyAsync(s =>
                        s.StudentCardNumber == cardNumber &&
                        s.UserId != _userId);

                    if (cardExists)
                    {
                        MessageBox.Show(
                            "Студентський квиток із таким номером " +
                            "вже зареєстрований.");

                        return;
                    }
                }

                // Особисті дані
                _user.FirstName = firstName;
                _user.LastName = lastName;

                _user.MiddleName =
                    string.IsNullOrWhiteSpace(MiddleNameBox.Text)
                    ? null
                    : MiddleNameBox.Text.Trim();

                _user.Email = email;
                _user.Username = username;

                _user.Phone =
                    string.IsNullOrWhiteSpace(PhoneBox.Text)
                    ? null
                    : PhoneBox.Text.Trim();

                _user.IsActive =
                    IsActiveCheckBox.IsChecked == true;

                // Навчальна інформація
                if (isStudent)
                {
                    if (_user.Student == null)
                    {
                        // Створення відсутнього профілю студента
                        var student = new WpfApp1.Models.Student
                        {
                            UserId = _user.UserId,
                            StudentCardNumber = cardNumber,
                            Faculty = faculty,
                            GroupName = groupName
                        };

                        _db.Students.Add(student);
                    }
                    else
                    {
                        // Оновлення наявного профілю
                        _user.Student.StudentCardNumber = cardNumber;
                        _user.Student.Faculty = faculty;
                        _user.Student.GroupName = groupName;
                    }
                }

                await _db.SaveChangesAsync();

                MessageBox.Show(
                    "Дані користувача успішно збережено.",
                    "Збереження",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await LoadUserAsync();
            }
            catch (DbUpdateException ex)
            {
                MessageBox.Show(
                    "Не вдалося зберегти зміни.\n\n" +
                    ex.GetBaseException().Message,
                    "Помилка бази даних",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка збереження:\n" +
                    ex.GetBaseException().Message);
            }
        }

        // ==========================================
        // ВИДАЛЕННЯ КОРИСТУВАЧА
        // ==========================================

        private async void DeleteButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_user == null)
                return;

            // Заборона видалення власного облікового запису
            if (_user.UserId == _adminUserId)
            {
                MessageBox.Show(
                    "Ви не можете видалити власний обліковий запис.",
                    "Видалення заборонено",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var confirmation = MessageBox.Show(
                $"Ви дійсно хочете видалити користувача:\n\n" +
                $"{_user.FirstName} {_user.LastName}\n" +
                $"Нікнейм: {_user.Username}\n\n" +
                "Цю операцію не можна буде скасувати.",
                "Підтвердження видалення",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirmation != MessageBoxResult.Yes)
                return;

            try
            {
                await using var transaction =
                    await _db.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                // Перевіряємо наявність профілю студента
                var student = await _db.Students
                    .FirstOrDefaultAsync(s => s.UserId == _userId);

                if (student != null)
                {
                    bool hasResidents = await _db.Residents
                        .AnyAsync(r => r.StudentId == student.StudentId);

                    bool hasApplications = await _db.Applications
                        .AnyAsync(a => a.StudentId == student.StudentId);

                    // Історію проживання та заявок не видаляємо
                    if (hasResidents || hasApplications)
                    {
                        await transaction.RollbackAsync();

                        var deactivate = MessageBox.Show(
                            "Цей студент має історію проживання " +
                            "або заявки в системі.\n\n" +
                            "Фізичне видалення неможливе, " +
                            "оскільки це порушить зв'язки бази даних.\n\n" +
                            "Деактивувати обліковий запис замість видалення?",
                            "Наявні пов'язані записи",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (deactivate == MessageBoxResult.Yes)
                        {
                            using var deactivateDb = new ApplicationDbContext();

                            var userToDeactivate = await deactivateDb.Users
                                .FirstOrDefaultAsync(u => u.UserId == _userId);

                            if (userToDeactivate != null)
                            {
                                userToDeactivate.IsActive = false;

                                await deactivateDb.SaveChangesAsync();

                                MessageBox.Show(
                                    "Обліковий запис успішно деактивовано.");

                                DialogResult = true;
                            }
                        }

                        return;
                    }

                    // Видаляємо профіль студента,
                    // якщо він не має залежних записів
                    _db.Students.Remove(student);
                }

                // Видаляємо користувача
                var userToDelete = await _db.Users
                    .FirstOrDefaultAsync(u => u.UserId == _userId);

                if (userToDelete == null)
                {
                    await transaction.RollbackAsync();

                    MessageBox.Show("Користувача вже видалено.");
                    return;
                }

                _db.Users.Remove(userToDelete);

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                MessageBox.Show(
                    "Користувача успішно видалено.",
                    "Видалення",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка видалення користувача:\n" +
                    ex.GetBaseException().Message,
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ==========================================
        // ЗАКРИТТЯ
        // ==========================================

        private void CloseButton_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _db.Dispose();
            base.OnClosed(e);
        }
    }
}
