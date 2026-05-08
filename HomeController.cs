using Microsoft.AspNetCore.Mvc;

namespace FranchiseMonitoring.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            var userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(role))
            {
                Console.WriteLine("HOME INDEX: No active session. Redirecting to Login.");
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }

            Console.WriteLine($"HOME INDEX: Authenticated user {userId} with role '{role}'. Redirecting...");

            if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Dashboard", "Admin");
            
            if (role.Equals("Business Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Dashboard", "Business");
            
            if (role.Equals("Franchise Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Dashboard", "Franchise");

            Console.WriteLine($"HOME INDEX: Unrecognized role '{role}'. Redirecting to Logout.");
            return RedirectToAction("Logout", "Account");
        }
        
        public IActionResult Error()
        {
            return View();
        }
    }
}
