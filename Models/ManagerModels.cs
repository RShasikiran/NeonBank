namespace NeonBank.Models
{
    public class KycDocument
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string DocumentType { get; set; } = "National ID"; // National ID, Passport, Driver's License
        public string DocumentNumber { get; set; } = string.Empty;
        public string? ImagePath { get; set; }  // Path to uploaded image
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public DateTime SubmittedDate { get; set; } = DateTime.Now;
        public DateTime? ReviewedDate { get; set; }
        public string? ReviewedBy { get; set; }
        public string? Notes { get; set; }
        public virtual User? User { get; set; }
    }

    public class AuditLog
    {
        public int Id { get; set; }
        public string ActorName { get; set; } = string.Empty;
        public string ActorRole { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string IpAddress { get; set; } = string.Empty;
    }

    public class InterestRate
    {
        public int Id { get; set; }
        public string AccountType { get; set; } = "Savings";
        public decimal Rate { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.Now;
        public string UpdatedBy { get; set; } = string.Empty;
    }
}