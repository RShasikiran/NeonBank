using Microsoft.EntityFrameworkCore;
using NeonBank.Models;

namespace NeonBank.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<SupportMessage> SupportMessages { get; set; }
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<LoanApplication> LoanApplications { get; set; }
        public DbSet<KycDocument> KycDocuments { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<InterestRate> InterestRates { get; set; }
        public DbSet<FixedDeposit> FixedDeposits { get; set; }
        public DbSet<RecurringDeposit> RecurringDeposits { get; set; }
        public DbSet<Beneficiary> Beneficiaries { get; set; }
        public DbSet<ChequeRequest> ChequeRequests { get; set; }
        public DbSet<LoanRepayment> LoanRepayments { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<TicketReply> TicketReplies { get; set; }
        public DbSet<FaqItem> FaqItems { get; set; }
        public DbSet<CallbackRequest> CallbackRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Account>().Property(a => a.Balance).HasPrecision(18, 2);
            modelBuilder.Entity<Transaction>().Property(t => t.Amount).HasPrecision(18, 2);
            modelBuilder.Entity<LoanApplication>().Property(l => l.RequestedAmount).HasPrecision(18, 2);
            modelBuilder.Entity<InterestRate>().Property(i => i.Rate).HasPrecision(5, 2);
            modelBuilder.Entity<FixedDeposit>().Property(f => f.Principal).HasPrecision(18, 2);
            modelBuilder.Entity<FixedDeposit>().Property(f => f.InterestRate).HasPrecision(5, 2);
            modelBuilder.Entity<FixedDeposit>().Property(f => f.MaturityAmount).HasPrecision(18, 2);
            modelBuilder.Entity<FixedDeposit>().Property(f => f.MonthlyInstallment).HasPrecision(18, 2);
            modelBuilder.Entity<RecurringDeposit>().Property(r => r.MonthlyAmount).HasPrecision(18, 2);
            modelBuilder.Entity<RecurringDeposit>().Property(r => r.InterestRate).HasPrecision(5, 2);
            modelBuilder.Entity<RecurringDeposit>().Property(r => r.TotalDeposited).HasPrecision(18, 2);
            modelBuilder.Entity<LoanRepayment>().Property(l => l.EmiAmount).HasPrecision(18, 2);
            modelBuilder.Entity<LoanRepayment>().Property(l => l.PrincipalComponent).HasPrecision(18, 2);
            modelBuilder.Entity<LoanRepayment>().Property(l => l.InterestComponent).HasPrecision(18, 2);
            modelBuilder.Entity<LoanRepayment>().Property(l => l.OutstandingBalance).HasPrecision(18, 2);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Account).WithOne(a => a.User)
                .HasForeignKey<Account>(a => a.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Account).WithMany(a => a.Transactions)
                .HasForeignKey(t => t.AccountId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LoanApplication>()
                .HasOne(l => l.User).WithMany()
                .HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<LoanApplication>()
                .HasOne(l => l.Account).WithMany()
                .HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<KycDocument>()
                .HasOne(k => k.User).WithMany()
                .HasForeignKey(k => k.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<FixedDeposit>()
                .HasOne(f => f.User).WithMany()
                .HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<FixedDeposit>()
                .HasOne(f => f.Account).WithMany()
                .HasForeignKey(f => f.AccountId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<RecurringDeposit>()
                .HasOne(r => r.User).WithMany()
                .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<RecurringDeposit>()
                .HasOne(r => r.Account).WithMany()
                .HasForeignKey(r => r.AccountId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Beneficiary>()
                .HasOne(b => b.User).WithMany()
                .HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ChequeRequest>()
                .HasOne(c => c.User).WithMany()
                .HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ChequeRequest>()
                .HasOne(c => c.Account).WithMany()
                .HasForeignKey(c => c.AccountId).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LoanRepayment>()
                .HasOne(r => r.Loan).WithMany()
                .HasForeignKey(r => r.LoanId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User).WithMany()
                .HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SupportTicket>()
                .HasOne(t => t.User).WithMany()
                .HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TicketReply>()
                .HasOne(r => r.Ticket).WithMany(t => t.Replies)
                .HasForeignKey(r => r.TicketId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CallbackRequest>()
                .HasOne(c => c.User).WithMany()
                .HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InterestRate>().HasData(
                new InterestRate { Id = 1, AccountType = "Savings", Rate = 3.50m, LastUpdated = new DateTime(2026, 1, 1), UpdatedBy = "System" },
                new InterestRate { Id = 2, AccountType = "FixedDeposit", Rate = 6.75m, LastUpdated = new DateTime(2026, 1, 1), UpdatedBy = "System" },
                new InterestRate { Id = 3, AccountType = "PersonalLoan", Rate = 10.50m, LastUpdated = new DateTime(2026, 1, 1), UpdatedBy = "System" },
                new InterestRate { Id = 4, AccountType = "HomeLoan", Rate = 8.50m, LastUpdated = new DateTime(2026, 1, 1), UpdatedBy = "System" },
                new InterestRate { Id = 5, AccountType = "VehicleLoan", Rate = 9.25m, LastUpdated = new DateTime(2026, 1, 1), UpdatedBy = "System" },
                new InterestRate { Id = 6, AccountType = "RecurringDeposit", Rate = 5.50m, LastUpdated = new DateTime(2026, 1, 1), UpdatedBy = "System" }
            );

            modelBuilder.Entity<FaqItem>().HasData(
                new FaqItem { Id = 1, Category = "Account", Question = "How do I check my account balance?", Answer = "You can check your balance on the Dashboard after logging in. The balance is displayed prominently at the top.", DisplayOrder = 1, IsActive = true },
                new FaqItem { Id = 2, Category = "Account", Question = "How do I transfer funds to another account?", Answer = "Go to 'Fund Transfer' from the navigation menu. Enter the recipient's account number and the amount, then click 'Send Money'.", DisplayOrder = 2, IsActive = true },
                new FaqItem { Id = 3, Category = "KYC", Question = "Why is KYC verification required?", Answer = "KYC (Know Your Customer) is a mandatory regulatory requirement. It helps us verify your identity and protect your account from fraud.", DisplayOrder = 1, IsActive = true },
                new FaqItem { Id = 4, Category = "KYC", Question = "How long does KYC verification take?", Answer = "KYC verification typically takes 1-2 business days after you submit your documents. You will be notified once approved.", DisplayOrder = 2, IsActive = true },
                new FaqItem { Id = 5, Category = "Loans", Question = "How do I apply for a loan?", Answer = "Navigate to 'Loan Application' from the menu. Fill in the amount and purpose, and submit. A manager will review your application within 24 hours.", DisplayOrder = 1, IsActive = true },
                new FaqItem { Id = 6, Category = "Loans", Question = "What is the EMI for my loan?", Answer = "Use our EMI Calculator on the Loan Application page to calculate your monthly installments based on amount, interest rate, and tenure.", DisplayOrder = 2, IsActive = true },
                new FaqItem { Id = 7, Category = "Deposits", Question = "What is a Fixed Deposit (FD)?", Answer = "A Fixed Deposit allows you to deposit a lump sum for a fixed tenure at a guaranteed interest rate. The maturity amount is credited to your account at the end of the tenure.", DisplayOrder = 1, IsActive = true },
                new FaqItem { Id = 8, Category = "Deposits", Question = "What is a Recurring Deposit (RD)?", Answer = "A Recurring Deposit lets you deposit a fixed amount every month for a set tenure. It earns interest and is ideal for building savings gradually.", DisplayOrder = 2, IsActive = true },
                new FaqItem { Id = 9, Category = "Security", Question = "What should I do if I suspect unauthorized activity?", Answer = "Contact support immediately via a support ticket or raise an urgent callback request. You can also freeze your account temporarily from your Profile page.", DisplayOrder = 1, IsActive = true },
                new FaqItem { Id = 10, Category = "Security", Question = "Is my data safe with NeonBank?", Answer = "Yes. All your data is encrypted and stored securely. We use industry-standard security practices and regular audits to protect your information.", DisplayOrder = 2, IsActive = true }
            );
        }
    }
}