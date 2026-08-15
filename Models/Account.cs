namespace NeonBank.Models
{
    public class Account
    {
        public int AccountId { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public int UserId { get; set; }
        public bool IsFrozen { get; set; } = false;
        public string KycStatus { get; set; } = "Pending"; // Pending, Approved, Rejected

        // BCrypt hash of the customer's 4-6 digit transaction PIN. Null = not set yet
        // (customer will be prompted to set one before their first transfer).
        public string? TransactionPinHash { get; set; }

        // Navigation property
        public virtual User? User { get; set; }
        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}