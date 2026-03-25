namespace NeonBank.Models
{
    public class LoanApplication
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int AccountId { get; set; }
        public decimal RequestedAmount { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public DateTime AppliedDate { get; set; } = DateTime.Now;
        public DateTime? ReviewedDate { get; set; }
        public string? ReviewedBy { get; set; }
        public string? RejectionReason { get; set; }

        // Simulated credit score (0-850)
        public int CreditScore { get; set; } = new Random().Next(550, 820);

        // Navigation
        public virtual User? User { get; set; }
        public virtual Account? Account { get; set; }
    }
}
