
using Microsoft.EntityFrameworkCore;
using WpfApp1.Data;
using WpfApp1.Models;

namespace WpfApp1.Services
{
    public class AuthService
    {
        
        public async Task<(bool Success, string Message)> RegisterAsync(
            User user,
            Student student,
            string password)
        {
            using var db = new ApplicationDbContext();

            
            bool usernameExists = await db.Users
                .AnyAsync(u => u.Username == user.Username);

            if (usernameExists)
                return (false, "Це ім'я користувача вже використовується.");

            
            bool phoneExists = await db.Users
                .AnyAsync(u => u.Phone == user.Phone);

            if (phoneExists)
                return (false, "Цей номер телефону вже використовується.");

            
            bool emailExists = await db.Users
                .AnyAsync(u => u.Email == user.Email);

            if (emailExists)
                return (false, "Користувач з такою поштою вже існує.");

            
            bool studentCardExists = await db.Students
                .AnyAsync(s => s.StudentCardNumber == student.StudentCardNumber);

            if (studentCardExists)
                return (false, "Студентський квиток із таким номером вже зареєстрований.");

            
            var studentRole = await db.Roles
                .FirstOrDefaultAsync(r => r.RoleName == "Student");

            if (studentRole == null)
                return (false, "Роль Student не знайдено.");

            
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            try
            {
                
                user.RoleId = studentRole.RoleId;
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
                user.IsActive = true;
                user.CreatedAt = DateTime.Now;

                
                db.Users.Add(user);
                await db.SaveChangesAsync();

                
                student.UserId = user.UserId;

                db.Students.Add(student);
                await db.SaveChangesAsync();

                
                await transaction.CommitAsync();

                return (true, "Реєстрація успішна! Профіль студента створено.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        
        public async Task<User?> LoginAsync(
            string username,
            string password)
        {
            using var db = new ApplicationDbContext();

            var user = await db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.Username == username ||
                    u.Email == username);

            if (user == null)
                return null;

            if (!user.IsActive)
                return null;

            if (!BCrypt.Net.BCrypt.Verify(
                password, user.PasswordHash))
                return null;

            return user;
        }
    }
}
