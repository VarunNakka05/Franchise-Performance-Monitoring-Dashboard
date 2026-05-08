using FranchiseMonitoring.Models;

namespace FranchiseMonitoring.Services
{
    public interface IAuthService
    {
        string HashPassword(string password);
        bool VerifyPassword(string password, string hash);
        User? Authenticate(string username, string password);
        User? Register(User user, string password);
        bool UserExists(string username, string email);
    }
}
