using FranchiseMonitoring.Attributes;
using FranchiseMonitoring.Data;
using FranchiseMonitoring.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FranchiseMonitoring.Controllers
{
    [NoCache]
    public class FranchiseController : Controller
    {
        private readonly AppDbContext _context;

        public FranchiseController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Franchise Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");
            
            string userIdStr = HttpContext.Session.GetString("UserId") ?? "0";
            int userId = int.Parse(userIdStr);
            try
            {
                var franchise = _context.Franchises
                    .Include(f => f.Metrics)
                    .Include(f => f.Business)
                    .Include(f => f.ScoreRecord)
                    .FirstOrDefault(f => f.OwnerId == userId);
                
                if (franchise == null)
                {
                    ViewBag.Businesses = _context.Businesses.ToList();
                    return View("SetupFranchise");
                }

                // Initialize collections to avoid null reference in view
                franchise.Metrics ??= new List<Metric>();
                franchise.Business ??= new Business();

                // Prepare Chart Data (Sales Trend - Monthly) - Safe navigation
                var metrics = franchise.Metrics;
                var monthlySales = metrics
                    .Where(m => m.DateRecorded.Year == DateTime.Now.Year)
                    .GroupBy(m => m.DateRecorded.Month)
                    .Select(g => new { Month = g.Key, Sales = g.Sum(m => m.Sales) })
                    .OrderBy(x => x.Month)
                    .ToList();

                var months = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedMonthNames.Take(12).ToList();
                var salesDataList = new List<decimal>();
                for (int i = 1; i <= 12; i++)
                {
                    salesDataList.Add(monthlySales.FirstOrDefault(m => m.Month == i)?.Sales ?? 0);
                }

                ViewBag.SalesLabels = string.Join(",", months.Select(m => $"'{m}'"));
                ViewBag.SalesData = string.Join(",", salesDataList);

                return View(franchise);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"FRANCHISE DASHBOARD ERROR: {ex.Message}");
                Console.Error.WriteLine(ex.StackTrace);
                TempData["Error"] = $"Error loading dashboard: {ex.Message}. Please ensure your franchise setup is complete.";
                
                // Return to an empty view with a basic franchise object to prevent null reference in view
                var emptyFranchise = new Franchise { Name = "Error Loading", Owner = new User { Username = "Owner" } };
                return View(emptyFranchise);
            }
        }

        public IActionResult Reports()
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Franchise Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");
            
            string userIdStr = HttpContext.Session.GetString("UserId") ?? "0";
            int userId = int.Parse(userIdStr);
            try
            {
                var franchise = _context.Franchises.Include(f => f.Metrics)
                                                   .FirstOrDefault(f => f.OwnerId == userId);
                
                if (franchise == null) return RedirectToAction("Dashboard");

                // Get Today's Sales - Ensure list is not null
                var todaySales = (franchise.Metrics ?? new List<Metric>())
                    .Where(m => m.DateRecorded.Date == DateTime.Today && (m.QuantitySold > 0 || m.Sales > 0))
                    .ToList();
                ViewBag.TodaySales = todaySales;
                ViewBag.TotalDailyRevenue = todaySales.Any() ? todaySales.Sum(m => m.Sales) : 0m;

                // Get Stock Report - Ensure distinct products and handle nulls
                var stockReport = (franchise.Metrics ?? new List<Metric>())
                    .Where(m => !string.IsNullOrEmpty(m.ProductName))
                    .GroupBy(m => m.ProductName)
                    .Select(g => g.OrderByDescending(m => m.DateRecorded).First())
                    .ToList();
                ViewBag.StockReport = stockReport;

                return View(franchise);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"FRANCHISE REPORTS ERROR: {ex.Message}");
                Console.Error.WriteLine(ex.StackTrace);
                // Return to dashboard with error message instead of generic error page
                TempData["Error"] = $"Error loading reports: {ex.Message}. Please ensure data is recorded correctly.";
                return RedirectToAction("Dashboard");
            }
        }

        [HttpPost]
        public IActionResult UpdateMetrics(int franchiseId, string productName, int quantitySold, decimal unitPrice, int stock, int minStockLevel, int orders, int successfulOrders, double rating)
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Franchise Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");

            try
            {
                var franchise = _context.Franchises.Find(franchiseId);
                if (franchise != null)
                {
                    decimal sales = quantitySold * unitPrice;
                    var metric = new Metric
                    {
                        FranchiseId = franchiseId,
                        ProductName = productName,
                        QuantitySold = quantitySold,
                        UnitPrice = unitPrice,
                        Sales = sales,
                        Stock = stock,
                        MinStockLevel = minStockLevel,
                        Orders = orders,
                        SuccessfulOrders = successfulOrders,
                        Rating = rating,
                        Quality = orders > 0 ? (double)successfulOrders / orders * 100 : 0,
                        Revenue = sales * 0.9m,
                        Profit = sales * 0.2m,
                        DateRecorded = DateTime.Now
                    };

                    _context.Metrics.Add(metric);
                    _context.SaveChanges();
                    TempData["Success"] = "Metrics updated successfully!";
                }
            }
            catch
            {
                TempData["Error"] = "Failed to update metrics.";
            }
            return RedirectToAction("Reports");
        }

        public IActionResult Profile()
        {
             var role = HttpContext.Session.GetString("Role")?.Trim();
             if (role == null || !role.Equals("Franchise Owner", StringComparison.OrdinalIgnoreCase))
                 return RedirectToAction("Login", "Account");
             
             string userIdStr = HttpContext.Session.GetString("UserId") ?? "0";
             int userId = int.Parse(userIdStr);
             try
             {
                 var user = _context.Users.Find(userId);
                 if (user == null)
                 {
                     return RedirectToAction("Logout", "Account");
                 }
                 var franchise = _context.Franchises.Include(f => f.Business).FirstOrDefault(f => f.OwnerId == userId);
                 
                 ViewBag.Franchise = franchise;
                 return View(user);
             }
             catch (Exception ex)
             {
                 Console.Error.WriteLine($"FRANCHISE PROFILE ERROR: {ex.Message}");
                 TempData["Error"] = "Failed to load user profile.";
                 return RedirectToAction("Error", "Home");
             }
        }

        [HttpPost]
        public IActionResult CreateFranchise(Franchise franchise)
        {
             var role = HttpContext.Session.GetString("Role")?.Trim();
             if (role == null || !role.Equals("Franchise Owner", StringComparison.OrdinalIgnoreCase))
                 return RedirectToAction("Login", "Account");

             string userIdStr = HttpContext.Session.GetString("UserId") ?? "0";
             int userId = int.Parse(userIdStr);
             franchise.OwnerId = userId;
             franchise.CreatedAt = DateTime.Now;
             
             _context.Franchises.Add(franchise);
             _context.SaveChanges();
             
             return RedirectToAction("Dashboard");
        }
    }
}
