using System.Security.Cryptography;
using System.Text;
using FranchiseMonitoring.Data;
using FranchiseMonitoring.Models;

namespace FranchiseMonitoring.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;

        public AuthService(AppDbContext context)
        {
            _context = context;
        }

        public string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }
        }

        public bool VerifyPassword(string password, string hash)
        {
            return HashPassword(password) == hash;
        }

        public User? Authenticate(string username, string password)
        {
            try
            {
                var user = _context.Users.FirstOrDefault(u => u.Username.ToLower() == username.ToLower());
                if (user == null)
                {
                    Console.WriteLine($"AUTH: User not found (case-insensitive check): {username}");
                    return null;
                }
                
                if (!VerifyPassword(password, user.Password))
                {
                    Console.WriteLine($"AUTH: Password mismatch for user: {username}");
                    return null;
                }
                
                return user;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"AUTH ERROR: {ex.Message}");
                throw;
            }
        }

        public User? Register(User user, string password)
        {
            if (UserExists(user.Username, user.Email)) return null;
            
            user.Password = HashPassword(password);
            user.CreatedAt = DateTime.Now;
            
            _context.Users.Add(user);
            _context.SaveChanges();
            
            return user;
        }

        public bool UserExists(string username, string email)
        {
            return _context.Users.Any(u => u.Username.ToLower() == username.ToLower() || u.Email.ToLower() == email.ToLower());
        }
    }
}
