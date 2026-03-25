namespace NeonBank.Models
{
    // ─── FIXED DEPOSIT ────────────────────────────────────────────────────
    public class FixedDeposit
    {
        public int Id { get; set; }
        public string FdNumber { get; set; } = string.Empty;
        public int UserId { get; set; }
        public int AccountId { get; set; }
        public decimal Principal { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public string Type { get; set; } = "FD";              // "FD"
        public decimal? MonthlyInstallment { get; set; }      // unused for FD, kept for compat
        public DateTime StartDate { get; set; } = DateTime.Now;
        public DateTime MaturityDate { get; set; }
        public decimal MaturityAmount { get; set; }
        public string Status { get; set; } = "Active";        // Active, Closed
        public virtual User? User { get; set; }
        public virtual Account? Account { get; set; }
    }

    // ─── RECURRING DEPOSIT ────────────────────────────────────────────────
    public class RecurringDeposit
    {
        public int Id { get; set; }
        public string RdNumber { get; set; } = string.Empty;
        public int UserId { get; set; }
        public int AccountId { get; set; }
        public decimal MonthlyAmount { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public int PaidInstallments { get; set; } = 0;        // renamed from InstallmentsPaid
        public decimal TotalDeposited { get; set; } = 0;
        public DateTime StartDate { get; set; } = DateTime.Now;
        public DateTime MaturityDate { get; set; }
        public string Status { get; set; } = "Active";        // Active, Closed
        public virtual User? User { get; set; }
        public virtual Account? Account { get; set; }
    }

    // ─── BENEFICIARY ─────────────────────────────────────────────────────
    public class Beneficiary
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string NickName { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public string BeneficiaryName { get; set; } = string.Empty;
        public DateTime AddedDate { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;
        public virtual User? User { get; set; }
    }

    // ─── CHEQUE REQUEST ───────────────────────────────────────────────────
    public class ChequeRequest
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int AccountId { get; set; }
        public string RequestType { get; set; } = "New Chequebook"; // New Chequebook, Stop Cheque
        public int? ChequeNumber { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Processed, Rejected
        public DateTime RequestDate { get; set; } = DateTime.Now;
        public DateTime? ProcessedDate { get; set; }
        public virtual User? User { get; set; }
        public virtual Account? Account { get; set; }
    }

    // ─── LOAN REPAYMENT ───────────────────────────────────────────────────
    // Property names match ApplicationDbContext: EmiAmount, LoanId, Loan
    public class LoanRepayment
    {
        public int Id { get; set; }
        public int LoanId { get; set; }
        public int InstallmentNumber { get; set; }
        public decimal EmiAmount { get; set; }
        public decimal PrincipalComponent { get; set; }
        public decimal InterestComponent { get; set; }
        public decimal OutstandingBalance { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? PaidDate { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue
        public virtual LoanApplication? Loan { get; set; }
    }

    // ─── NOTIFICATION ─────────────────────────────────────────────────────
    public class Notification
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = "Info"; // Info, Success, Warning, Alert
        public bool IsRead { get; set; } = false;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public virtual User? User { get; set; }
    }

    // ─── SUPPORT TICKET ───────────────────────────────────────────────────
    public class SupportTicket
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = "General"; // General, Transaction, Loan, KYC, Account, Technical
        public string Status { get; set; } = "Open"; // Open, InProgress, Resolved, Closed
        public string Priority { get; set; } = "Normal"; // Low, Normal, High, Urgent
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? ResolvedDate { get; set; }
        public string? AssignedTo { get; set; }
        public string? Resolution { get; set; }
        public virtual User? User { get; set; }
        public virtual ICollection<TicketReply> Replies { get; set; } = new List<TicketReply>();
    }

    public class TicketReply
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string SenderRole { get; set; } = "Customer";
        public string Message { get; set; } = string.Empty;
        public DateTime SentDate { get; set; } = DateTime.Now;
        public virtual SupportTicket? Ticket { get; set; }
    }

    // ─── FAQ ITEM ─────────────────────────────────────────────────────────
    // Property name matches ApplicationDbContext: DisplayOrder (not OrderIndex)
    public class FaqItem
    {
        public int Id { get; set; }
        public string Category { get; set; } = "General";
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
        public int DisplayOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    // ─── CALLBACK REQUEST ─────────────────────────────────────────────────
    public class CallbackRequest
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string PreferredTime { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Scheduled, Completed
        public DateTime RequestDate { get; set; } = DateTime.Now;
        public DateTime? ScheduledTime { get; set; }
        public virtual User? User { get; set; }
    }
}