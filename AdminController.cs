using FranchiseMonitoring.Attributes;
using FranchiseMonitoring.Data;
using FranchiseMonitoring.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FranchiseMonitoring.Controllers
{
    [NoCache]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");

            try
            {
                var stats = new
                {
                    TotalUsers = _context.Users.Count(),
                    TotalBusinesses = _context.Businesses.Count(),
                    TotalFranchises = _context.Franchises.Count(),
                    TotalRevenue = _context.Metrics.Any() ? _context.Metrics.Sum(m => m.Revenue) : 0m
                };
                ViewBag.Stats = stats;
                return View();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"ADMIN DASHBOARD ERROR: {ex.Message}");
                TempData["Error"] = "Failed to load admin statistics. Please ensure the database tables are created and seeded correctly.";
                return RedirectToAction("Error", "Home");
            }
        }
    }
}
