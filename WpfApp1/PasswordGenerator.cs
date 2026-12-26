namespace WpfApp1
{
    public class PasswordGenerator
    {
        public static string GenerateHash(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }
    }
}