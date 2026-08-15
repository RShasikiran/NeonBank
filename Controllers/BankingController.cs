using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NeonBank.Data;
using NeonBank.Models;
using System.Security.Claims;

namespace NeonBank.Controllers
{
    [Authorize]
    public class BankingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHostEnvironment _env;

        public BankingController(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor, IWebHostEnvironment env)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _env = env;
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private string GetUserName() => User.Identity?.Name ?? "Unknown";
        private string GetUserRole() => User.FindFirstValue(ClaimTypes.Role) ?? "Customer";

        private async Task WriteAuditLog(string action, string details)
        {
            var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            _context.AuditLogs.Add(new AuditLog { ActorName = GetUserName(), ActorRole = GetUserRole(), Action = action, Details = details, Timestamp = DateTime.Now, IpAddress = ip });
            await _context.SaveChangesAsync();
        }

        private async Task<bool> IsKycApproved(int userId)
        {
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            return account?.KycStatus == "Approved";
        }

        // ═══════════════════════════════════════════════════════
        // CORE CUSTOMER FEATURES
        // ═══════════════════════════════════════════════════════

        public async Task<IActionResult> Dashboard()
        {
            var userId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(userId))
            { TempData["Error"] = "Please complete KYC before accessing banking services."; return RedirectToAction("Profile"); }

            var account = await _context.Accounts.Include(a => a.Transactions).FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) { TempData["Error"] = "No account found."; return RedirectToAction("Index", "Home"); }
            if (account.IsFrozen) { TempData["Error"] = "Your account is frozen. Please contact support."; return RedirectToAction("Index", "Home"); }

            ViewBag.Beneficiaries = await _context.Beneficiaries.Where(b => b.UserId == userId && b.IsActive).ToListAsync();
            return View(account);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetTransactionPin(string? currentPin, string newPin, string confirmPin)
        {
            var userId = GetUserId();
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) { TempData["Error"] = "Account not found."; return RedirectToAction("Profile"); }

            if (!string.IsNullOrEmpty(account.TransactionPinHash))
            {
                // Changing an existing PIN requires the current one.
                if (string.IsNullOrWhiteSpace(currentPin) || !BCrypt.Net.BCrypt.Verify(currentPin, account.TransactionPinHash))
                { TempData["Error"] = "Current PIN is incorrect."; return RedirectToAction("Profile"); }
            }

            if (string.IsNullOrWhiteSpace(newPin) || newPin.Length < 4 || newPin.Length > 6 || !newPin.All(char.IsDigit))
            { TempData["Error"] = "PIN must be 4-6 digits."; return RedirectToAction("Profile"); }
            if (newPin != confirmPin) { TempData["Error"] = "PINs do not match."; return RedirectToAction("Profile"); }

            account.TransactionPinHash = BCrypt.Net.BCrypt.HashPassword(newPin);
            await _context.SaveChangesAsync();
            await WriteAuditLog("Transaction PIN Set", "Customer set/updated their transaction PIN");
            TempData["Success"] = "Transaction PIN updated successfully.";
            return RedirectToAction("Profile");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Transfer(string receiverAccNo, decimal amount, string pin)
        {
            var senderId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(senderId)) { TempData["Error"] = "KYC required."; return RedirectToAction("Profile"); }

            var senderAcc = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == senderId);
            if (senderAcc == null || senderAcc.IsFrozen) { TempData["Error"] = "Account issue. Contact support."; return RedirectToAction("Dashboard"); }
            if (amount <= 0) { TempData["Error"] = "Amount must be greater than zero."; return RedirectToAction("Dashboard"); }
            if (senderAcc.AccountNumber == receiverAccNo) { TempData["Error"] = "Cannot transfer to your own account."; return RedirectToAction("Dashboard"); }

            if (string.IsNullOrEmpty(senderAcc.TransactionPinHash))
            { TempData["Error"] = "You haven't set a transaction PIN yet. Set one in your Profile before transferring."; return RedirectToAction("Dashboard"); }
            if (string.IsNullOrWhiteSpace(pin) || !BCrypt.Net.BCrypt.Verify(pin, senderAcc.TransactionPinHash))
            { TempData["Error"] = "Incorrect transaction PIN."; return RedirectToAction("Dashboard"); }

            var receiverAcc = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == receiverAccNo);
            if (receiverAcc == null) { TempData["Error"] = "Recipient account not found."; return RedirectToAction("Dashboard"); }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Re-fetch sender balance inside the transaction to guard against a race
                // between the check above and this write (e.g. two simultaneous transfers).
                await _context.Entry(senderAcc).ReloadAsync();
                if (senderAcc.Balance < amount) { TempData["Error"] = $"Insufficient funds. Balance: ${senderAcc.Balance:N2}"; return RedirectToAction("Dashboard"); }

                senderAcc.Balance -= amount;
                receiverAcc.Balance += amount;
                _context.Transactions.AddRange(
                    new Transaction { AccountId = senderAcc.AccountId, Amount = -amount, Type = "Transfer", Description = $"Transfer to {receiverAccNo}", TransactionDate = DateTime.Now },
                    new Transaction { AccountId = receiverAcc.AccountId, Amount = amount, Type = "Transfer", Description = $"Transfer from {senderAcc.AccountNumber}", TransactionDate = DateTime.Now }
                );
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "Transfer failed. Please try again.";
                return RedirectToAction("Dashboard");
            }
            await WriteAuditLog("Fund Transfer", $"${amount:N2} to {receiverAccNo}");
            TempData["Success"] = $"Transferred ${amount:N2} to {receiverAccNo} successfully.";
            return RedirectToAction("Dashboard");
        }

        private const int PageSize = 20;

        public async Task<IActionResult> TransactionHistory(int page = 1)
        {
            var userId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(userId)) { TempData["Error"] = "KYC required."; return RedirectToAction("Profile"); }
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) return RedirectToAction("Index", "Home");

            if (page < 1) page = 1;
            var query = _context.Transactions.Where(t => t.AccountId == account.AccountId).OrderByDescending(t => t.TransactionDate);
            int totalCount = await query.CountAsync();
            var pageItems = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            ViewBag.PagerAction = "TransactionHistory";
            return View(pageItems);
        }

        public async Task<IActionResult> Profile()
        {
            var userId = GetUserId();
            var user = await _context.Users.Include(u => u.Account).FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null) return RedirectToAction("Login", "Account");
            ViewBag.MyLoans = await _context.LoanApplications.Where(l => l.UserId == userId).OrderByDescending(l => l.AppliedDate).ToListAsync();
            ViewBag.KycDoc = await _context.KycDocuments.Where(k => k.UserId == userId).OrderByDescending(k => k.SubmittedDate).FirstOrDefaultAsync();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitKyc(string documentType, string documentNumber, IFormFile? documentImage)
        {
            if (string.IsNullOrWhiteSpace(documentNumber)) { TempData["Error"] = "Document number required."; return RedirectToAction("Profile"); }
            if (documentImage == null || documentImage.Length == 0) { TempData["Error"] = "Please upload a photo of your identity document."; return RedirectToAction("Profile"); }

            // Validate file type (extension + declared content-type) and size before touching disk.
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
            var allowedContentTypes = new[] { "image/jpeg", "image/png", "application/pdf" };
            var ext = Path.GetExtension(documentImage.FileName).ToLowerInvariant();
            const long maxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

            if (!allowedExtensions.Contains(ext) || !allowedContentTypes.Contains(documentImage.ContentType))
            { TempData["Error"] = "Only JPG, PNG, or PDF files are allowed."; return RedirectToAction("Profile"); }
            if (documentImage.Length > maxFileSizeBytes)
            { TempData["Error"] = "File is too large. Maximum size is 5MB."; return RedirectToAction("Profile"); }

            var userId = GetUserId();
            var existing = await _context.KycDocuments.FirstOrDefaultAsync(k => k.UserId == userId && k.Status == "Pending");
            if (existing != null) { TempData["Error"] = "You already have a pending KYC submission."; return RedirectToAction("Profile"); }

            var uploadsFolder = Path.Combine(_env.WebRootPath, "kyc-uploads");
            Directory.CreateDirectory(uploadsFolder);
            // Use a system-generated GUID filename (not the raw extension of user-controlled input) to avoid path/name tricks.
            var fileName = $"kyc_{userId}_{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
            using (var stream = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.Create))
                await documentImage.CopyToAsync(stream);

            _context.KycDocuments.Add(new KycDocument { UserId = userId, DocumentType = documentType, DocumentNumber = documentNumber, ImagePath = $"/kyc-uploads/{fileName}", Status = "Pending", SubmittedDate = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["Success"] = "KYC submitted. A manager will review shortly.";
            return RedirectToAction("Profile");
        }

        // ═══════════════════════════════════════════════════════
        // BATCH 2: LOAN + EMI + REPAYMENT SCHEDULE
        // ═══════════════════════════════════════════════════════

        // Deterministic credit score based on real account activity — not random.
        // Base 600, adjusted by on-time EMI repayment ratio, savings behaviour (FD/RD),
        // account balance tier, and any overdue installments. Clamped to 300-900,
        // the standard real-world credit score range.
        private async Task<int> CalculateCreditScoreAsync(int userId)
        {
            int score = 600;

            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) return score;

            // Repayment history: the single biggest factor in a real credit score.
            var allRepayments = await _context.LoanRepayments
                .Include(r => r.Loan)
                .Where(r => r.Loan!.UserId == userId && r.DueDate < DateTime.Now)
                .ToListAsync();
            if (allRepayments.Count > 0)
            {
                int paidOnTime = allRepayments.Count(r => r.Status == "Paid");
                int overdue = allRepayments.Count(r => r.Status != "Paid" && r.DueDate < DateTime.Now);
                double onTimeRatio = (double)paidOnTime / allRepayments.Count;
                score += (int)(onTimeRatio * 150);   // up to +150 for perfect repayment history
                score -= overdue * 25;                // -25 per overdue/missed installment
            }

            // Savings behaviour: active FDs/RDs signal financial discipline.
            int activeFds = await _context.FixedDeposits.CountAsync(f => f.UserId == userId && f.Status == "Active");
            score += Math.Min(activeFds * 15, 60);    // capped at +60

            // Account balance tier (light weight — balance alone doesn't make creditworthiness).
            if (account.Balance >= 50000) score += 40;
            else if (account.Balance >= 10000) score += 20;
            else if (account.Balance >= 1000) score += 5;

            // Rejected loan applications are a mild negative signal.
            int rejectedLoans = await _context.LoanApplications.CountAsync(l => l.UserId == userId && l.Status == "Rejected");
            score -= rejectedLoans * 10;

            return Math.Clamp(score, 300, 900);
        }

        public async Task<IActionResult> RequestLoan()
        {
            var userId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(userId)) { TempData["Error"] = "KYC required to apply for a loan."; return RedirectToAction("Profile"); }
            ViewBag.MyLoans = await _context.LoanApplications.Where(l => l.UserId == userId).OrderByDescending(l => l.AppliedDate).ToListAsync();
            ViewBag.InterestRates = await _context.InterestRates.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitLoan(decimal amount, string purpose, string loanType, int tenureMonths)
        {
            var userId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(userId)) { TempData["Error"] = "KYC required."; return RedirectToAction("Profile"); }
            if (amount <= 0) { TempData["Error"] = "Amount must be greater than zero."; return RedirectToAction("RequestLoan"); }
            if (string.IsNullOrWhiteSpace(purpose)) { TempData["Error"] = "Please specify purpose."; return RedirectToAction("RequestLoan"); }
            if (await _context.LoanApplications.AnyAsync(l => l.UserId == userId && l.Status == "Pending")) { TempData["Error"] = "You already have a pending application."; return RedirectToAction("RequestLoan"); }

            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) { TempData["Error"] = "Account not found."; return RedirectToAction("RequestLoan"); }

            _context.LoanApplications.Add(new LoanApplication
            {
                UserId = userId,
                AccountId = account.AccountId,
                RequestedAmount = amount,
                Purpose = $"[{loanType}|{tenureMonths}m] {purpose}",
                Status = "Pending",
                AppliedDate = DateTime.Now,
                CreditScore = await CalculateCreditScoreAsync(userId)
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Loan application for ${amount:N2} submitted. A manager will review within 24 hours.";
            return RedirectToAction("RequestLoan");
        }

        public IActionResult EmiCalculator()
        {
            ViewBag.InterestRates = _context.InterestRates.ToList();
            return View();
        }

        public async Task<IActionResult> LoanRepaymentSchedule(int loanId)
        {
            var userId = GetUserId();
            var loan = await _context.LoanApplications.Include(l => l.Account).FirstOrDefaultAsync(l => l.Id == loanId && l.UserId == userId);
            if (loan == null) { TempData["Error"] = "Loan not found."; return RedirectToAction("RequestLoan"); }
            var repayments = await _context.LoanRepayments.Where(r => r.LoanId == loanId).OrderBy(r => r.InstallmentNumber).ToListAsync();
            ViewBag.Loan = loan;
            return View(repayments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayEmi(int repaymentId)
        {
            var userId = GetUserId();
            var repayment = await _context.LoanRepayments
                .Include(r => r.Loan).ThenInclude(l => l!.Account)
                .FirstOrDefaultAsync(r => r.Id == repaymentId);

            if (repayment == null || repayment.Loan?.UserId != userId) { TempData["Error"] = "Repayment not found."; return RedirectToAction("RequestLoan"); }
            if (repayment.Status == "Paid") { TempData["Error"] = "Already paid."; return RedirectToAction("LoanRepaymentSchedule", new { loanId = repayment.LoanId }); }

            var account = repayment.Loan!.Account!;
            using var emiTx = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.Entry(account).ReloadAsync();
                if (account.Balance < repayment.EmiAmount) { TempData["Error"] = $"Insufficient balance. EMI: ${repayment.EmiAmount:N2}"; return RedirectToAction("LoanRepaymentSchedule", new { loanId = repayment.LoanId }); }

                account.Balance -= repayment.EmiAmount;
                repayment.Status = "Paid";
                repayment.PaidDate = DateTime.Now;
                _context.Transactions.Add(new Transaction { AccountId = account.AccountId, Amount = -repayment.EmiAmount, Type = "EMI Payment", Description = $"EMI #{repayment.InstallmentNumber} — Loan #{repayment.LoanId}", TransactionDate = DateTime.Now });
                await _context.SaveChangesAsync();
                await emiTx.CommitAsync();
            }
            catch
            {
                await emiTx.RollbackAsync();
                TempData["Error"] = "EMI payment failed. Please try again.";
                return RedirectToAction("LoanRepaymentSchedule", new { loanId = repayment.LoanId });
            }
            TempData["Success"] = $"EMI #{repayment.InstallmentNumber} of ${repayment.EmiAmount:N2} paid successfully.";
            return RedirectToAction("LoanRepaymentSchedule", new { loanId = repayment.LoanId });
        }

        // ═══════════════════════════════════════════════════════
        // BATCH 1: FD / RD
        // ═══════════════════════════════════════════════════════

        public async Task<IActionResult> FixedDeposits()
        {
            var userId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(userId)) { TempData["Error"] = "KYC required."; return RedirectToAction("Profile"); }
            var fds = await _context.FixedDeposits.Where(f => f.UserId == userId).OrderByDescending(f => f.StartDate).ToListAsync();
            ViewBag.InterestRates = await _context.InterestRates.ToListAsync();
            ViewBag.Balance = (await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId))?.Balance ?? 0;
            ViewBag.RDs = await _context.RecurringDeposits.Where(r => r.UserId == userId).OrderByDescending(r => r.StartDate).ToListAsync();
            return View(fds);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFD(decimal principal, int tenureMonths, string fdType)
        {
            var userId = GetUserId();
            if (principal <= 0 || principal < 500) { TempData["Error"] = "Minimum amount is $500."; return RedirectToAction("FixedDeposits"); }
            if (tenureMonths < 3) { TempData["Error"] = "Minimum tenure is 3 months."; return RedirectToAction("FixedDeposits"); }

            // Interest rate is always looked up server-side — never trust a client-supplied rate.
            var rateRecord = await _context.InterestRates.FirstOrDefaultAsync(r => r.AccountType == "FixedDeposit");
            if (rateRecord == null) { TempData["Error"] = "FD interest rate not configured."; return RedirectToAction("FixedDeposits"); }
            decimal interestRate = rateRecord.Rate;

            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) { TempData["Error"] = "Account not found."; return RedirectToAction("FixedDeposits"); }

            decimal maturityAmount = principal * (decimal)Math.Pow((double)(1 + interestRate / 100 / 12), tenureMonths);

            using var fdTx = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.Entry(account).ReloadAsync();
                if (account.Balance < principal) { TempData["Error"] = "Insufficient balance."; return RedirectToAction("FixedDeposits"); }

                account.Balance -= principal;
                _context.FixedDeposits.Add(new FixedDeposit
                {
                    FdNumber = "FD-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    UserId = userId,
                    AccountId = account.AccountId,
                    Principal = principal,
                    InterestRate = interestRate,
                    TenureMonths = tenureMonths,
                    Type = "FD",
                    MonthlyInstallment = null,
                    StartDate = DateTime.Now,
                    MaturityDate = DateTime.Now.AddMonths(tenureMonths),
                    MaturityAmount = Math.Round(maturityAmount, 2),
                    Status = "Active"
                });
                _context.Transactions.Add(new Transaction { AccountId = account.AccountId, Amount = -principal, Type = "FD Created", Description = $"FD of ${principal:N2} for {tenureMonths} months at {interestRate}% p.a.", TransactionDate = DateTime.Now });
                await _context.SaveChangesAsync();
                await fdTx.CommitAsync();
            }
            catch
            {
                await fdTx.RollbackAsync();
                TempData["Error"] = "FD creation failed. Please try again.";
                return RedirectToAction("FixedDeposits");
            }
            await WriteAuditLog("FD Created", $"{GetUserName()} created FD of ${principal:N2}");
            TempData["Success"] = $"FD created! Matures on {DateTime.Now.AddMonths(tenureMonths):MMM dd, yyyy} with ${Math.Round(maturityAmount, 2):N2}.";
            return RedirectToAction("FixedDeposits");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CloseFD(int fdId)
        {
            var userId = GetUserId();
            var fd = await _context.FixedDeposits.Include(f => f.Account).FirstOrDefaultAsync(f => f.Id == fdId && f.UserId == userId);
            if (fd == null || fd.Status != "Active") { TempData["Error"] = "FD not found or already closed."; return RedirectToAction("FixedDeposits"); }

            bool earlyClose = DateTime.Now < fd.MaturityDate;
            decimal payout = earlyClose ? fd.Principal + (fd.MaturityAmount - fd.Principal) * 0.9m : fd.MaturityAmount;
            payout = Math.Round(payout, 2);

            using var closeTx = await _context.Database.BeginTransactionAsync();
            try
            {
                fd.Account!.Balance += payout;
                fd.Status = "Closed";
                _context.Transactions.Add(new Transaction { AccountId = fd.Account.AccountId, Amount = payout, Type = "FD Closed", Description = $"FD closure — ${payout:N2} credited" + (earlyClose ? " (early closure penalty applied)" : ""), TransactionDate = DateTime.Now });
                await _context.SaveChangesAsync();
                await closeTx.CommitAsync();
            }
            catch
            {
                await closeTx.RollbackAsync();
                TempData["Error"] = "FD closure failed. Please try again.";
                return RedirectToAction("FixedDeposits");
            }
            TempData["Success"] = $"FD closed. ${payout:N2} credited to your account.";
            return RedirectToAction("FixedDeposits");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRD(decimal monthlyAmount, int tenureMonths)
        {
            var userId = GetUserId();
            if (monthlyAmount < 100) { TempData["Error"] = "Minimum RD amount is $100/month."; return RedirectToAction("FixedDeposits"); }
            if (tenureMonths < 6) { TempData["Error"] = "Minimum RD tenure is 6 months."; return RedirectToAction("FixedDeposits"); }

            var rdRateRecord = await _context.InterestRates.FirstOrDefaultAsync(r => r.AccountType == "RecurringDeposit");
            if (rdRateRecord == null) { TempData["Error"] = "RD interest rate not configured."; return RedirectToAction("FixedDeposits"); }
            decimal interestRate = rdRateRecord.Rate;

            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) { TempData["Error"] = "Account not found."; return RedirectToAction("FixedDeposits"); }
            if (account.Balance < monthlyAmount) { TempData["Error"] = "Insufficient balance for first installment."; return RedirectToAction("FixedDeposits"); }

            account.Balance -= monthlyAmount;
            var rd = new RecurringDeposit
            {
                RdNumber = "RD-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                UserId = userId,
                AccountId = account.AccountId,
                MonthlyAmount = monthlyAmount,
                InterestRate = interestRate,
                TenureMonths = tenureMonths,
                PaidInstallments = 1,
                TotalDeposited = monthlyAmount,
                StartDate = DateTime.Now,
                MaturityDate = DateTime.Now.AddMonths(tenureMonths)
            };
            _context.RecurringDeposits.Add(rd);
            _context.Transactions.Add(new Transaction { AccountId = account.AccountId, Amount = -monthlyAmount, Type = "RD Created", Description = $"RD opened — 1st installment ${monthlyAmount:N2}", TransactionDate = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["Success"] = $"RD started! Monthly installment of ${monthlyAmount:N2} for {tenureMonths} months.";
            return RedirectToAction("FixedDeposits");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayRDInstallment(int rdId)
        {
            var userId = GetUserId();
            var rd = await _context.RecurringDeposits.Include(r => r.Account).FirstOrDefaultAsync(r => r.Id == rdId && r.UserId == userId);
            if (rd == null || rd.Status != "Active") { TempData["Error"] = "RD not found."; return RedirectToAction("FixedDeposits"); }
            if (rd.PaidInstallments >= rd.TenureMonths) { TempData["Error"] = "All installments already paid."; return RedirectToAction("FixedDeposits"); }

            var account = rd.Account!;
            using var rdTx = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.Entry(account).ReloadAsync();
                if (account.Balance < rd.MonthlyAmount) { TempData["Error"] = $"Insufficient balance. Installment: ${rd.MonthlyAmount:N2}"; return RedirectToAction("FixedDeposits"); }

                account.Balance -= rd.MonthlyAmount;
                rd.PaidInstallments++;
                rd.TotalDeposited += rd.MonthlyAmount;
                if (rd.PaidInstallments >= rd.TenureMonths)
                {
                    decimal r = rd.InterestRate / 100m / 12m;
                    decimal maturity = rd.MonthlyAmount * rd.TenureMonths * (1 + r * (rd.TenureMonths + 1) / 2);
                    decimal interest = Math.Round(maturity - rd.TotalDeposited, 2);
                    account.Balance += rd.TotalDeposited + interest;
                    rd.Status = "Closed";
                    _context.Transactions.Add(new Transaction { AccountId = account.AccountId, Amount = rd.TotalDeposited + interest, Type = "RD Matured", Description = $"RD matured — ${rd.TotalDeposited + interest:N2} credited", TransactionDate = DateTime.Now });
                    TempData["Success"] = $"RD matured! ${rd.TotalDeposited + interest:N2} credited to your account.";
                }
                else
                {
                    _context.Transactions.Add(new Transaction { AccountId = account.AccountId, Amount = -rd.MonthlyAmount, Type = "RD Installment", Description = $"RD installment #{rd.PaidInstallments} — ${rd.MonthlyAmount:N2}", TransactionDate = DateTime.Now });
                    TempData["Success"] = $"Installment #{rd.PaidInstallments} of ${rd.MonthlyAmount:N2} paid.";
                }
                await _context.SaveChangesAsync();
                await rdTx.CommitAsync();
            }
            catch
            {
                await rdTx.RollbackAsync();
                TempData["Error"] = "RD installment payment failed. Please try again.";
            }
            return RedirectToAction("FixedDeposits");
        }

        // ═══════════════════════════════════════════════════════
        // BATCH 1: BENEFICIARIES
        // ═══════════════════════════════════════════════════════

        public async Task<IActionResult> Beneficiaries()
        {
            var userId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(userId)) { TempData["Error"] = "KYC required."; return RedirectToAction("Profile"); }
            return View(await _context.Beneficiaries.Where(b => b.UserId == userId && b.IsActive).OrderBy(b => b.NickName).ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBeneficiary(string nickName, string accountNumber, string beneficiaryName)
        {
            var userId = GetUserId();
            if (string.IsNullOrWhiteSpace(nickName) || string.IsNullOrWhiteSpace(accountNumber) || string.IsNullOrWhiteSpace(beneficiaryName))
            { TempData["Error"] = "All fields are required."; return RedirectToAction("Beneficiaries"); }
            if (!await _context.Accounts.AnyAsync(a => a.AccountNumber == accountNumber)) { TempData["Error"] = "Account number not found in NeonBank."; return RedirectToAction("Beneficiaries"); }
            if (await _context.Beneficiaries.AnyAsync(b => b.UserId == userId && b.AccountNumber == accountNumber && b.IsActive)) { TempData["Error"] = "Already in your beneficiaries."; return RedirectToAction("Beneficiaries"); }

            _context.Beneficiaries.Add(new Beneficiary { UserId = userId, NickName = nickName, AccountNumber = accountNumber, BeneficiaryName = beneficiaryName, AddedDate = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Beneficiary '{nickName}' added.";
            return RedirectToAction("Beneficiaries");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveBeneficiary(int beneficiaryId)
        {
            var userId = GetUserId();
            var b = await _context.Beneficiaries.FirstOrDefaultAsync(b => b.Id == beneficiaryId && b.UserId == userId);
            if (b != null) { b.IsActive = false; await _context.SaveChangesAsync(); TempData["Success"] = "Beneficiary removed."; }
            return RedirectToAction("Beneficiaries");
        }

        // ═══════════════════════════════════════════════════════
        // BATCH 1: CHEQUE SERVICES
        // ═══════════════════════════════════════════════════════

        public async Task<IActionResult> ChequeServices()
        {
            var userId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(userId)) { TempData["Error"] = "KYC required."; return RedirectToAction("Profile"); }
            return View(await _context.ChequeRequests.Where(c => c.UserId == userId).OrderByDescending(c => c.RequestDate).ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitChequeRequest(string requestType, int? chequeNumber, string reason)
        {
            var userId = GetUserId();
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) { TempData["Error"] = "Account not found."; return RedirectToAction("ChequeServices"); }
            _context.ChequeRequests.Add(new ChequeRequest { UserId = userId, AccountId = account.AccountId, RequestType = requestType, ChequeNumber = chequeNumber, Reason = reason ?? "", RequestDate = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Cheque request ({requestType}) submitted.";
            return RedirectToAction("ChequeServices");
        }

        // ═══════════════════════════════════════════════════════
        // BATCH 3: SPENDING ANALYTICS
        // ═══════════════════════════════════════════════════════

        public async Task<IActionResult> SpendingAnalytics()
        {
            var userId = GetUserId();
            if (User.IsInRole("Customer") && !await IsKycApproved(userId)) { TempData["Error"] = "KYC required."; return RedirectToAction("Profile"); }
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) return RedirectToAction("Index", "Home");

            var transactions = await _context.Transactions
                .Where(t => t.AccountId == account.AccountId && t.TransactionDate >= DateTime.Now.AddDays(-30))
                .OrderByDescending(t => t.TransactionDate).ToListAsync();

            ViewBag.CategoryTotals = transactions.Where(t => t.Amount < 0)
                .GroupBy(t => t.Type)
                .Select(g => new { Category = g.Key, Total = Math.Abs(g.Sum(t => t.Amount)) })
                .OrderByDescending(x => x.Total).ToList();

            ViewBag.TotalSpent = transactions.Where(t => t.Amount < 0).Sum(t => Math.Abs(t.Amount));
            ViewBag.TotalReceived = transactions.Where(t => t.Amount > 0).Sum(t => t.Amount);
            ViewBag.TransactionCount = transactions.Count;
            ViewBag.CreditScore = await CalculateCreditScoreAsync(userId);
            ViewBag.ActiveFDs = await _context.FixedDeposits.CountAsync(f => f.UserId == userId && f.Status == "Active");
            ViewBag.ActiveLoans = await _context.LoanApplications.CountAsync(l => l.UserId == userId && l.Status == "Approved");
            return View(account);
        }

        // ═══════════════════════════════════════════════════════
        // BATCH 4: SUPPORT TICKETS
        // ═══════════════════════════════════════════════════════

        public async Task<IActionResult> SupportTickets()
        {
            var userId = GetUserId();
            return View(await _context.SupportTickets.Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedDate).ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTicket(string subject, string description, string category, string priority)
        {
            var userId = GetUserId();
            var ticketNumber = "TKT-" + DateTime.Now.ToString("yyyyMMdd") + "-" + new Random().Next(1000, 9999);
            _context.SupportTickets.Add(new SupportTicket { UserId = userId, TicketNumber = ticketNumber, Subject = subject, Description = description, Category = category, Priority = priority, Status = "Open", CreatedDate = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Ticket {ticketNumber} created successfully.";
            return RedirectToAction("SupportTickets");
        }

        public async Task<IActionResult> TicketDetail(int id)
        {
            var userId = GetUserId();
            SupportTicket? ticket;
            if (User.IsInRole("Manager") || User.IsInRole("Admin"))
                ticket = await _context.SupportTickets.Include(t => t.User).Include(t => t.Replies).FirstOrDefaultAsync(t => t.Id == id);
            else
                ticket = await _context.SupportTickets.Include(t => t.Replies).FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (ticket == null) { TempData["Error"] = "Ticket not found."; return RedirectToAction("SupportTickets"); }
            return View(ticket);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReplyTicket(int ticketId, string message)
        {
            var userId = GetUserId();
            var isStaff = User.IsInRole("Manager") || User.IsInRole("Admin");
            var ticket = await _context.SupportTickets.FindAsync(ticketId);
            if (ticket == null || (!isStaff && ticket.UserId != userId))
            { TempData["Error"] = "Ticket not found."; return RedirectToAction("SupportTickets"); }
            _context.TicketReplies.Add(new TicketReply { TicketId = ticketId, SenderName = GetUserName(), SenderRole = GetUserRole(), Message = message, SentDate = DateTime.Now });
            if (ticket.Status == "Open") ticket.Status = "InProgress";
            await _context.SaveChangesAsync();
            TempData["Success"] = "Reply sent.";
            return RedirectToAction("TicketDetail", new { id = ticketId });
        }

        [Authorize(Roles = "Manager,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResolveTicket(int ticketId, string resolution)
        {
            var ticket = await _context.SupportTickets.FindAsync(ticketId);
            if (ticket == null) { TempData["Error"] = "Ticket not found."; return RedirectToAction("ManagerTickets"); }
            ticket.Status = "Resolved"; ticket.Resolution = resolution; ticket.ResolvedDate = DateTime.Now; ticket.AssignedTo = GetUserName();
            _context.TicketReplies.Add(new TicketReply { TicketId = ticketId, SenderName = GetUserName(), SenderRole = GetUserRole(), Message = $"This ticket has been resolved: {resolution}", SentDate = DateTime.Now });
            await _context.SaveChangesAsync();
            await WriteAuditLog("Ticket Resolved", $"Ticket #{ticketId} resolved by {GetUserName()}");
            TempData["Success"] = "Ticket resolved.";
            return RedirectToAction("ManagerTickets");
        }

        [Authorize(Roles = "Manager,Admin")]
        public async Task<IActionResult> ManagerTickets(int page = 1)
        {
            ViewBag.OpenCount = await _context.SupportTickets.CountAsync(t => t.Status == "Open");
            ViewBag.InProgressCount = await _context.SupportTickets.CountAsync(t => t.Status == "InProgress");

            if (page < 1) page = 1;
            var query = _context.SupportTickets.Include(t => t.User).OrderByDescending(t => t.CreatedDate);
            int totalCount = await query.CountAsync();
            var pageItems = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            ViewBag.PagerAction = "ManagerTickets";
            return View(pageItems);
        }

        // ═══════════════════════════════════════════════════════
        // BATCH 4: FAQ
        // ═══════════════════════════════════════════════════════

        public async Task<IActionResult> Faq()
        {
            return View(await _context.FaqItems.Where(f => f.IsActive).OrderBy(f => f.Category).ThenBy(f => f.DisplayOrder).ToListAsync());
        }

        // ═══════════════════════════════════════════════════════
        // BATCH 4: CONTACT SUPPORT & CALLBACK
        // ═══════════════════════════════════════════════════════

        public IActionResult ContactSupport() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(string subject, string message)
        {
            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(message)) { TempData["Error"] = "Subject and message required."; return RedirectToAction("ContactSupport"); }
            _context.SupportMessages.Add(new SupportMessage { SenderName = GetUserName(), Subject = subject, MessageContent = message, SentDate = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Message sent to support team.";
            return RedirectToAction("ContactSupport");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestCallback(string phoneNumber, string preferredTime, string reason)
        {
            var userId = GetUserId();
            _context.CallbackRequests.Add(new CallbackRequest { UserId = userId, PhoneNumber = phoneNumber, PreferredTime = preferredTime, Reason = reason, RequestDate = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Callback requested. Our team will contact you at your preferred time.";
            return RedirectToAction("ContactSupport");
        }

        // ═══════════════════════════════════════════════════════
        // ADMIN SECTION
        // ═══════════════════════════════════════════════════════

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminDashboard()
        {
            ViewBag.TotalUsers = await _context.Users.CountAsync();
            ViewBag.TotalManagers = await _context.Users.CountAsync(u => u.Role == "Manager");
            ViewBag.TotalCustomers = await _context.Users.CountAsync(u => u.Role == "Customer");
            ViewBag.FrozenAccounts = await _context.Accounts.CountAsync(a => a.IsFrozen);
            ViewBag.InterestRates = await _context.InterestRates.ToListAsync();
            ViewBag.RecentAuditLogs = await _context.AuditLogs.OrderByDescending(l => l.Timestamp).Take(10).ToListAsync();
            ViewBag.StaffUsers = await _context.Users.Where(u => u.Role == "Manager" || u.Role == "Admin").OrderBy(u => u.Role).ToListAsync();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEmployee(string fullName, string email, string password, string role)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) { TempData["Error"] = "All fields required."; return RedirectToAction("AdminDashboard"); }
            if (role != "Manager" && role != "Admin") { TempData["Error"] = "Invalid role."; return RedirectToAction("AdminDashboard"); }
            if (await _context.Users.AnyAsync(u => u.Email == email)) { TempData["Error"] = "Email already exists."; return RedirectToAction("AdminDashboard"); }
            _context.Users.Add(new User { FullName = fullName, Email = email, Password = BCrypt.Net.BCrypt.HashPassword(password), Role = role });
            await _context.SaveChangesAsync();
            await WriteAuditLog("Employee Created", $"Admin created {role} account for {fullName}");
            TempData["Success"] = $"{role} account created for {fullName}.";
            return RedirectToAction("AdminDashboard");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEmployeeRole(int userId, string newRole)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) { TempData["Error"] = "User not found."; return RedirectToAction("AdminDashboard"); }
            if (user.Role == "Admin" && newRole != "Admin" && await _context.Users.CountAsync(u => u.Role == "Admin") <= 1) { TempData["Error"] = "Cannot demote the only admin."; return RedirectToAction("AdminDashboard"); }
            var old = user.Role; user.Role = newRole;
            await _context.SaveChangesAsync();
            await WriteAuditLog("Role Changed", $"{user.FullName} role: {old} to {newRole}");
            TempData["Success"] = $"{user.FullName} updated to {newRole}.";
            return RedirectToAction("AdminDashboard");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminUpdateInterestRate(int rateId, decimal rate)
        {
            if (rate < 0 || rate > 100) { TempData["Error"] = "Rate must be 0-100."; return RedirectToAction("AdminDashboard"); }
            var ir = await _context.InterestRates.FindAsync(rateId);
            if (ir == null) { TempData["Error"] = "Rate not found."; return RedirectToAction("AdminDashboard"); }
            var old = ir.Rate; ir.Rate = rate; ir.LastUpdated = DateTime.Now; ir.UpdatedBy = GetUserName();
            await _context.SaveChangesAsync();
            await WriteAuditLog("Interest Rate Update", $"{ir.AccountType}: {old}% to {rate}%");
            TempData["Success"] = $"{ir.AccountType} rate updated to {rate}%.";
            return RedirectToAction("AdminDashboard");
        }

        [Authorize(Roles = "Admin,Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PostNews(string title, string content, string priority)
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content)) { TempData["Error"] = "Title and content required."; return RedirectToAction(User.IsInRole("Admin") ? "AdminDashboard" : "ManagerDashboard"); }
            _context.Announcements.Add(new Announcement { Title = title, Content = content, Priority = priority ?? "Normal", PostedDate = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Announcement broadcast.";
            return RedirectToAction(User.IsInRole("Admin") ? "AdminDashboard" : "ManagerDashboard");
        }

        // ═══════════════════════════════════════════════════════
        // MANAGER SECTION
        // ═══════════════════════════════════════════════════════

        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> ManagerDashboard()
        {
            var today = DateTime.Today;
            var todayTx = await _context.Transactions.Where(t => t.TransactionDate >= today).ToListAsync();
            ViewBag.TodayDeposits = todayTx.Where(t => t.Amount > 0).Sum(t => t.Amount);
            ViewBag.TodayWithdrawals = Math.Abs(todayTx.Where(t => t.Amount < 0).Sum(t => t.Amount));
            ViewBag.TotalVault = await _context.Accounts.SumAsync(a => a.Balance);
            ViewBag.PendingLoans = await _context.LoanApplications.CountAsync(l => l.Status == "Pending");
            ViewBag.PendingKyc = await _context.KycDocuments.CountAsync(k => k.Status == "Pending");
            ViewBag.FlaggedTx = await _context.Transactions.CountAsync(t => Math.Abs(t.Amount) >= 10000);
            ViewBag.FrozenAccounts = await _context.Accounts.CountAsync(a => a.IsFrozen);
            ViewBag.TotalClients = await _context.Users.CountAsync(u => u.Role == "Customer");
            ViewBag.InterestRates = await _context.InterestRates.ToListAsync();
            ViewBag.UnreadMessages = await _context.SupportMessages.CountAsync(m => !m.IsRead);
            ViewBag.OpenTickets = await _context.SupportTickets.CountAsync(t => t.Status == "Open" || t.Status == "InProgress");
            ViewBag.FlaggedTransactions = await _context.Transactions.Include(t => t.Account).ThenInclude(a => a!.User).Where(t => Math.Abs(t.Amount) >= 10000).OrderByDescending(t => t.TransactionDate).Take(5).ToListAsync();
            return View();
        }

        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> KycManagement()
        {
            return View(await _context.KycDocuments.Include(k => k.User).ThenInclude(u => u!.Account).OrderByDescending(k => k.SubmittedDate).ToListAsync());
        }

        [Authorize(Roles = "Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewKyc(int kycId, string decision, string? notes)
        {
            var kyc = await _context.KycDocuments.Include(k => k.User).ThenInclude(u => u!.Account).FirstOrDefaultAsync(k => k.Id == kycId);
            if (kyc == null) { TempData["Error"] = "KYC not found."; return RedirectToAction("KycManagement"); }
            kyc.Status = decision; kyc.ReviewedDate = DateTime.Now; kyc.ReviewedBy = GetUserName(); kyc.Notes = notes;
            if (kyc.User?.Account != null) kyc.User.Account.KycStatus = decision;
            await _context.SaveChangesAsync();
            await WriteAuditLog("KYC Review", $"KYC for {kyc.User?.FullName} marked {decision}");
            TempData["Success"] = $"KYC {decision.ToLower()} for {kyc.User?.FullName}.";
            return RedirectToAction("KycManagement");
        }

        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> AccountManagement(int page = 1)
        {
            if (page < 1) page = 1;
            var query = _context.Users.Include(u => u.Account).Where(u => u.Role == "Customer").OrderBy(u => u.FullName);
            int totalCount = await query.CountAsync();
            var pageItems = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            ViewBag.PagerAction = "AccountManagement";
            return View(pageItems);
        }

        [Authorize(Roles = "Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFreeze(int accountId)
        {
            var account = await _context.Accounts.Include(a => a.User).FirstOrDefaultAsync(a => a.AccountId == accountId);
            if (account == null) { TempData["Error"] = "Account not found."; return RedirectToAction("AccountManagement"); }
            account.IsFrozen = !account.IsFrozen;
            await _context.SaveChangesAsync();
            var action = account.IsFrozen ? "Frozen" : "Unfrozen";
            await WriteAuditLog($"Account {action}", $"{account.AccountNumber} ({account.User?.FullName}) {action.ToLower()}");
            TempData["Success"] = $"Account {account.AccountNumber} {action.ToLower()}.";
            return RedirectToAction("AccountManagement");
        }

        [Authorize(Roles = "Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCustomer(int userId, string fullName, string email)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) { TempData["Error"] = "User not found."; return RedirectToAction("AccountManagement"); }
            user.FullName = fullName; user.Email = email;
            await _context.SaveChangesAsync();
            await WriteAuditLog("Profile Edit", $"Manager updated {fullName}");
            TempData["Success"] = $"Profile for {fullName} updated.";
            return RedirectToAction("AccountManagement");
        }

        [Authorize(Roles = "Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPin(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) { TempData["Error"] = "User not found."; return RedirectToAction("AccountManagement"); }
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null) { TempData["Error"] = "Account not found."; return RedirectToAction("AccountManagement"); }

            account.TransactionPinHash = null; // clears the PIN — customer must set a new one before their next transfer
            await _context.SaveChangesAsync();
            await WriteAuditLog("PIN Reset", $"PIN reset for {user.FullName}");
            TempData["Success"] = $"PIN reset for {user.FullName}. They'll be asked to set a new PIN before their next transfer.";
            return RedirectToAction("AccountManagement");
        }

        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> LoanUnderwriting()
        {
            ViewBag.InterestRates = await _context.InterestRates.ToListAsync();
            return View(await _context.LoanApplications.Include(l => l.User).Include(l => l.Account).OrderByDescending(l => l.AppliedDate).ToListAsync());
        }

        [Authorize(Roles = "Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewLoan(int loanId, string decision, string? rejectionReason, int tenureMonths = 12)
        {
            var loan = await _context.LoanApplications.Include(l => l.Account).Include(l => l.User).FirstOrDefaultAsync(l => l.Id == loanId);
            if (loan == null) { TempData["Error"] = "Loan not found."; return RedirectToAction("LoanUnderwriting"); }

            loan.Status = decision; loan.ReviewedDate = DateTime.Now; loan.ReviewedBy = GetUserName(); loan.RejectionReason = rejectionReason;

            if (decision == "Approved" && loan.Account != null)
            {
                loan.Account.Balance += loan.RequestedAmount;
                _context.Transactions.Add(new Transaction { AccountId = loan.AccountId, Amount = loan.RequestedAmount, Type = "Loan Approved", Description = $"Loan Approved — ${loan.RequestedAmount:N2} disbursed", TransactionDate = DateTime.Now });

                // Parse loan type from purpose string e.g. "[PersonalLoan|12m] ..."
                string loanType = "PersonalLoan";
                if (loan.Purpose.Contains("[") && loan.Purpose.Contains("|"))
                    loanType = loan.Purpose.Split('[')[1].Split('|')[0];

                // Parse tenure from purpose
                int tenure = tenureMonths;
                if (loan.Purpose.Contains("|") && loan.Purpose.Contains("m]"))
                {
                    var tenureStr = loan.Purpose.Split('|')[1].Split('m')[0];
                    if (int.TryParse(tenureStr, out int parsed)) tenure = parsed;
                }

                var rateRecord = await _context.InterestRates.FirstOrDefaultAsync(r => r.AccountType == loanType)
                    ?? await _context.InterestRates.FirstOrDefaultAsync(r => r.AccountType == "PersonalLoan");
                decimal annualRate = rateRecord?.Rate ?? 10.5m;
                decimal monthlyRate = annualRate / 100m / 12m;
                decimal emi = loan.RequestedAmount * monthlyRate * (decimal)Math.Pow((double)(1 + monthlyRate), tenure)
                    / ((decimal)Math.Pow((double)(1 + monthlyRate), tenure) - 1);
                emi = Math.Round(emi, 2);
                decimal balance = loan.RequestedAmount;

                for (int i = 1; i <= tenure; i++)
                {
                    decimal interest = Math.Round(balance * monthlyRate, 2);
                    decimal principal = Math.Round(emi - interest, 2);
                    balance = Math.Round(balance - principal, 2);
                    _context.LoanRepayments.Add(new LoanRepayment
                    {
                        LoanId = loan.Id,
                        InstallmentNumber = i,
                        EmiAmount = emi,
                        PrincipalComponent = principal,
                        InterestComponent = interest,
                        OutstandingBalance = Math.Max(0, balance),
                        DueDate = DateTime.Now.AddMonths(i),
                        Status = "Pending"
                    });
                }
            }

            await _context.SaveChangesAsync();
            await WriteAuditLog($"Loan {decision}", $"Loan #{loanId} for {loan.User?.FullName} ${loan.RequestedAmount:N2} {decision.ToLower()}");
            TempData["Success"] = $"Loan #{loanId} {decision.ToLower()}.";
            return RedirectToAction("LoanUnderwriting");
        }

        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> FlaggedTransactions()
        {
            return View(await _context.Transactions.Include(t => t.Account).ThenInclude(a => a!.User).Where(t => Math.Abs(t.Amount) >= 10000).OrderByDescending(t => t.TransactionDate).ToListAsync());
        }

        [Authorize(Roles = "Manager,Admin")]
        public async Task<IActionResult> AuditLogs(int page = 1)
        {
            if (page < 1) page = 1;
            var query = _context.AuditLogs.OrderByDescending(l => l.Timestamp);
            int totalCount = await query.CountAsync();
            var pageItems = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            ViewBag.PagerAction = "AuditLogs";
            return View(pageItems);
        }

        [Authorize(Roles = "Manager,Admin")]
        public async Task<IActionResult> SupportInbox()
        {
            var messages = await _context.SupportMessages.OrderByDescending(m => m.SentDate).ToListAsync();
            foreach (var m in messages.Where(m => !m.IsRead)) m.IsRead = true;
            await _context.SaveChangesAsync();
            return View(messages);
        }

        [Authorize(Roles = "Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInterestRate(int rateId, decimal rate)
        {
            if (rate < 0 || rate > 100) { TempData["Error"] = "Rate must be 0-100."; return RedirectToAction("ManagerDashboard"); }
            var ir = await _context.InterestRates.FindAsync(rateId);
            if (ir == null) { TempData["Error"] = "Rate not found."; return RedirectToAction("ManagerDashboard"); }
            var old = ir.Rate; ir.Rate = rate; ir.LastUpdated = DateTime.Now; ir.UpdatedBy = GetUserName();
            await _context.SaveChangesAsync();
            await WriteAuditLog("Interest Rate Update", $"{ir.AccountType}: {old}% to {rate}%");
            TempData["Success"] = $"{ir.AccountType} rate updated to {rate}%.";
            return RedirectToAction("ManagerDashboard");
        }

        [Authorize(Roles = "Admin,Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyMonthlyInterest()
        {
            var savingsRate = await _context.InterestRates.FirstOrDefaultAsync(r => r.AccountType == "Savings");
            if (savingsRate == null) { TempData["Error"] = "Savings rate not configured."; return RedirectToAction(User.IsInRole("Admin") ? "AdminDashboard" : "ManagerDashboard"); }
            decimal monthlyRate = savingsRate.Rate / 100m / 12m;
            var accounts = await _context.Accounts.Where(a => a.Balance > 0 && !a.IsFrozen && a.KycStatus == "Approved").ToListAsync();
            int count = 0;
            foreach (var acc in accounts)
            {
                var interest = Math.Round(acc.Balance * monthlyRate, 2);
                if (interest > 0) { acc.Balance += interest; _context.Transactions.Add(new Transaction { AccountId = acc.AccountId, Amount = interest, Type = "Interest", Description = $"Monthly savings interest at {savingsRate.Rate}% p.a.", TransactionDate = DateTime.Now }); count++; }
            }
            await _context.SaveChangesAsync();
            await WriteAuditLog("Monthly Interest Applied", $"Applied to {count} accounts at {savingsRate.Rate}%");
            TempData["Success"] = $"Monthly interest applied to {count} accounts.";
            return RedirectToAction(User.IsInRole("Admin") ? "AdminDashboard" : "ManagerDashboard");
        }
    }
}