using Microsoft.AspNetCore.Mvc;
using NeonBank.Data;
using NeonBank.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace NeonBank.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(User model)
        {
            if (!ModelState.IsValid)
                return View(model);

            bool emailExists = await _context.Users.AnyAsync(u => u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "This email is already registered.");
                return View(model);
            }

            model.Role = "Customer";
            model.Password = BCrypt.Net.BCrypt.HashPassword(model.Password);

            _context.Users.Add(model);
            await _context.SaveChangesAsync();

            var account = new Account
            {
                UserId = model.UserId,
                AccountNumber = "NB-" + new Random().Next(1000000, 9999999).ToString(),
                Balance = 500.00m,
                KycStatus = "Pending"
            };
            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Account created! You received a $500 welcome bonus. Please log in and complete your KYC verification.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectBasedOnRole();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please enter both email and password.";
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user != null && BCrypt.Net.BCrypt.Verify(password, user.Password))
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role)
                };

                var identity = new ClaimsIdentity(claims, "CookieAuth");
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync("CookieAuth", principal);

                // Role-based redirect
                return user.Role switch
                {
                    "Admin" => RedirectToAction("AdminDashboard", "Banking"),
                    "Manager" => RedirectToAction("ManagerDashboard", "Banking"),
                    _ => RedirectToAction("Index", "Home")
                };
            }

            ViewBag.Error = "Invalid email or password. Please try again.";
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> FixPasswords()
        {
            var users = await _context.Users.ToListAsync();

            foreach (var user in users)
            {
                if (!user.Password.StartsWith("$2"))
                {
                    user.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);
                }
            }

            await _context.SaveChangesAsync();
            return Content("Passwords fixed successfully!");
        }
        private IActionResult RedirectBasedOnRole()
        {
            if (User.IsInRole("Admin")) return RedirectToAction("AdminDashboard", "Banking");
            if (User.IsInRole("Manager")) return RedirectToAction("ManagerDashboard", "Banking");
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            return RedirectToAction("Login");
        }
    }
}