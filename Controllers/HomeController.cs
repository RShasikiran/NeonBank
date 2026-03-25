using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NeonBank.Data;
using NeonBank.Models;

namespace NeonBank.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdStr))
                return RedirectToAction("Login", "Account");

            var userId = int.Parse(userIdStr);

            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.UserId == userId);

            if (account == null)
            {
                ViewBag.Error = "No account found linked to your profile. Please contact support.";
                ViewBag.News = new List<Announcement>();
                return View(account);
            }

            // Recent transactions for activity feed
            ViewBag.RecentTransactions = account.Transactions
                .OrderByDescending(t => t.TransactionDate)
                .Take(5)
                .ToList();

            // Beneficiaries for quick transfer dropdown
            ViewBag.Beneficiaries = await _context.Beneficiaries
                .Where(b => b.UserId == userId && b.IsActive)
                .OrderBy(b => b.NickName)
                .Take(5)
                .ToListAsync();

            // Summary counts
            ViewBag.ActiveFDs = await _context.FixedDeposits.CountAsync(f => f.UserId == userId && f.Status == "Active");
            ViewBag.ActiveRDs = await _context.RecurringDeposits.CountAsync(r => r.UserId == userId && r.Status == "Active");
            ViewBag.ActiveLoans = await _context.LoanApplications.CountAsync(l => l.UserId == userId && l.Status == "Approved");
            ViewBag.OpenTickets = await _context.SupportTickets.CountAsync(t => t.UserId == userId && (t.Status == "Open" || t.Status == "InProgress"));

            // Due EMIs in next 7 days
            ViewBag.PendingEMIs = await _context.LoanRepayments
                .Include(r => r.Loan)
                .CountAsync(r => r.Loan!.UserId == userId && r.Status == "Pending" && r.DueDate <= DateTime.Now.AddDays(7));

            // Announcements
            ViewBag.News = await _context.Announcements
                .OrderByDescending(a => a.PostedDate)
                .Take(3)
                .ToListAsync();

            return View(account);
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}