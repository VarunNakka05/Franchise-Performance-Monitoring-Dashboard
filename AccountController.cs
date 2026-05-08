using FranchiseMonitoring.Models;
using FranchiseMonitoring.Services;
using Microsoft.AspNetCore.Mvc;

namespace FranchiseMonitoring.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // Removed automatic redirect to Home/Index to prevent loop entry point.
            // If the user wants to go to dashboard, they can click Login or use the home link.
            return View();
        }

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Username and Password are required";
                return View();
            }
            try
            {
                var user = _authService.Authenticate(username.Trim(), password);
                if (user != null)
                {
                    HttpContext.Session.SetString("UserId", user.Id.ToString());
                    HttpContext.Session.SetString("Role", user.Role);
                    HttpContext.Session.SetString("Username", user.Username);
                    return RedirectToAction("Index", "Home");
                }

                if (!_authService.UserExists(username.Trim(), username.Trim()))
                {
                    ViewBag.Error = "Account not found. Please Register First";
                }
                else
                {
                    ViewBag.Error = "Invalid Username or Password";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"LOGIN ERROR: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                ViewBag.Error = $"Login failed due to a server error: {ex.Message}. Try again later.";
            }
            return View();
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(User user, string password, string confirmPassword)
        {
            if (password != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match";
                return View(user);
            }

            try
            {
                if (_authService.UserExists(user.Username, user.Email))
                {
                    ViewBag.Error = "Username or Email already exists";
                    return View(user);
                }

                var newUser = _authService.Register(user, password);
                if (newUser != null)
                {
                    TempData["Success"] = "Registration Successful! Please Login.";
                    return RedirectToAction("Login");
                }
                ViewBag.Error = "Registration Failed";
                return View(user);
            }
            catch
            {
                ViewBag.Error = "Registration failed due to a server error.";
                return View(user);
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            // Delete the session cookie by setting it to expire
            Response.Cookies.Delete(".AspNetCore.Session");
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ForgotPassword(string email)
        {
            // Logic to send password reset email would go here
            // For now, we'll just show a success message
            TempData["Success"] = "If an account with that email exists, a password reset link has been sent.";
            return RedirectToAction("Login");
        }
    }
}
