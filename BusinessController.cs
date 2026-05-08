using FranchiseMonitoring.Attributes;
using FranchiseMonitoring.Data;
using FranchiseMonitoring.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FranchiseMonitoring.Controllers
{
    [NoCache]
    public class BusinessController : Controller
    {
        private readonly AppDbContext _context;

        public BusinessController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Business Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");
            
            string userIdStr = HttpContext.Session.GetString("UserId") ?? "0";
            int userId = int.Parse(userIdStr);
            try
            {
                var business = _context.Businesses
                    .Include(b => b.Franchises).ThenInclude(f => f.Metrics)
                    .Include(b => b.Franchises).ThenInclude(f => f.ScoreRecord)
                    .FirstOrDefault(b => b.OwnerId == userId);
                
                if (business == null)
                {
                     return View("SetupBusiness");
                }

                // Initialize collections to avoid null reference in view
                business.Franchises ??= new List<Franchise>();
                foreach (var f in business.Franchises)
                {
                    try { f.Metrics ??= new List<Metric>(); } catch { f.Metrics = new List<Metric>(); }
                }
            
                var monthlyRevenue = new List<dynamic>();
                try
                {
                    monthlyRevenue = business.Franchises
                        .SelectMany(f => f.Metrics ?? new List<Metric>())
                        .Where(m => m.DateRecorded.Year == DateTime.Now.Year)
                        .GroupBy(m => m.DateRecorded.Month)
                        .Select(g => new { Month = g.Key, Revenue = g.Sum(m => m.Revenue) })
                        .OrderBy(x => x.Month)
                        .ToList<dynamic>();
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"REVENUE QUERY ERROR: {ex.Message}");
                    // Fallback to empty list if query fails due to schema issues
                    monthlyRevenue = new List<dynamic>();
                }

                var months = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedMonthNames.Take(12).ToList();
                var revenueData = new List<decimal>();
            
                for (int i = 1; i <= 12; i++)
                {
                    var monthData = monthlyRevenue.FirstOrDefault(m => m.Month == i);
                    revenueData.Add(monthData?.Revenue ?? 0);
                }

                ViewBag.RevenueLabels = string.Join(",", months.Select(m => $"'{m}'"));
                ViewBag.RevenueData = string.Join(",", revenueData);
                ViewBag.FranchiseCount = business.Franchises?.Count ?? 0;

                // Calculate average quality for the whole business from Franchises table
                double totalQuality = 0;
                int franchiseCount = 0;
                try
                {
                    foreach (var f in business.Franchises ?? new List<Franchise>())
                    {
                        totalQuality += f.ScoreRecord?.Score ?? f.QualityScore;
                        franchiseCount++;
                    }
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"QUALITY CALCULATION ERROR: {ex.Message}");
                }
                ViewBag.AverageQuality = franchiseCount > 0 ? totalQuality / franchiseCount : 0;

                return View(business);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"BUSINESS DASHBOARD ERROR: {ex.Message}");
                Console.Error.WriteLine(ex.StackTrace);
                TempData["Error"] = $"Error loading business dashboard: {ex.Message}. Please try again or contact support.";
                
                // Return an empty view or redirect with a clear error
                var emptyBusiness = new Business { Name = "Error Loading Data", Franchises = new List<Franchise>() };
                return View(emptyBusiness);
            }
        }

        public IActionResult Quality()
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Business Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");
            
            string userIdStr = HttpContext.Session.GetString("UserId") ?? "0";
            int userId = int.Parse(userIdStr);
            
            var business = _context.Businesses.Include(b => b.Franchises).ThenInclude(f => f.Owner)
                                              .Include(b => b.Franchises).ThenInclude(f => f.ScoreRecord)
                                              .FirstOrDefault(b => b.OwnerId == userId);
            
            if (business == null) return RedirectToAction("Dashboard");

            return View(business);
        }

        [HttpPost]
        public IActionResult UpdateQuality(int franchiseId, double score)
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Business Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");

            // Ensure FranchiseId is used to identify the correct record
            // Ensure the backend uses UPDATE instead of INSERT where possible
            var qualityEntry = _context.QualityScores.FirstOrDefault(q => q.FranchiseId == franchiseId);
            
            if (qualityEntry == null)
            {
                // First time setup - using INSERT only once
                qualityEntry = new QualityScore
                {
                    FranchiseId = franchiseId,
                    Score = score,
                    LastUpdated = DateTime.Now
                };
                _context.QualityScores.Add(qualityEntry);
            }
            else
            {
                // Subsequent updates - using UPDATE
                qualityEntry.Score = score;
                qualityEntry.LastUpdated = DateTime.Now;
                _context.QualityScores.Update(qualityEntry);
            }

            // Also update the Franchise model's QualityScore for consistency across the app
            var franchise = _context.Franchises.Find(franchiseId);
            if (franchise != null)
            {
                franchise.QualityScore = score;
                franchise.LastUpdated = DateTime.Now;
            }

            _context.SaveChanges();
            TempData["Success"] = $"Quality Score updated successfully!";
            
            return RedirectToAction("Quality");
        }

        public IActionResult Reports()
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Business Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");
            
            string userIdStr = HttpContext.Session.GetString("UserId") ?? "0";
            int userId = int.Parse(userIdStr);
            try
            {
                var business = _context.Businesses
                                      .Include(b => b.Franchises).ThenInclude(f => f.Metrics)
                                      .Include(b => b.Franchises).ThenInclude(f => f.Owner)
                                      .FirstOrDefault(b => b.OwnerId == userId);
                
                if (business == null) return RedirectToAction("Dashboard");

                // Initialize empty metrics collections if null to avoid UI errors
                if (business.Franchises != null)
                {
                    foreach (var franchise in business.Franchises)
                    {
                        if (franchise.Metrics == null) franchise.Metrics = new List<Metric>();
                    }
                }

                return View(business);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"BUSINESS REPORTS ERROR: {ex.Message}");
                Console.Error.WriteLine(ex.StackTrace);
                // Return to dashboard with error message instead of generic error page
                TempData["Error"] = $"Error loading business reports: {ex.Message}. Please ensure data is recorded correctly.";
                return RedirectToAction("Dashboard");
            }
        }

        public IActionResult Profile()
        {
             var role = HttpContext.Session.GetString("Role")?.Trim();
             if (role == null || !role.Equals("Business Owner", StringComparison.OrdinalIgnoreCase))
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
                 var business = _context.Businesses.Include(b => b.Franchises).FirstOrDefault(b => b.OwnerId == userId);
                 
                 ViewBag.Business = business;
                 ViewBag.FranchiseCount = business?.Franchises?.Count ?? 0;
                 return View(user);
             }
             catch (Exception ex)
             {
                 Console.Error.WriteLine($"BUSINESS PROFILE ERROR: {ex.Message}");
                 TempData["Error"] = $"Failed to load business owner profile: {ex.Message}";
                 
                 // Return the user model even if business load fails to prevent crash
                 var user = _context.Users.Find(userId);
                 return View(user);
             }
        }

        [HttpPost]
        public IActionResult CreateBusiness(Business business)
        {
            var role = HttpContext.Session.GetString("Role")?.Trim();
            if (role == null || !role.Equals("Business Owner", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Account");

            string userIdStr = HttpContext.Session.GetString("UserId") ?? "0";
            int userId = int.Parse(userIdStr);
            business.OwnerId = userId;
            business.CreatedAt = DateTime.Now;
            
            _context.Businesses.Add(business);
            _context.SaveChanges();
            
            return RedirectToAction("Dashboard");
        }
    }
}
