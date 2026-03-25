# NeonBank — ASP.NET Core MVC Banking System

A full-featured banking web application built with ASP.NET Core MVC, Entity Framework Core (Code-First), and Bootstrap 5.

## Features

- **Authentication**: Cookie-based with role support (Customer / Manager / Admin)
- **Customer Portal**: Dashboard, fund transfers, beneficiaries, transaction history
- **Deposits**: Fixed Deposits (FD) and Recurring Deposits (RD) with interest calculations
- **Loans**: Application submission, EMI calculator, repayment schedule, online EMI payments
- **KYC Verification**: Identity document upload and manager review workflow
- **Cheque Services**: New cheque book requests, stop cheque
- **Spending Analytics**: 30-day overview, category breakdown, credit score indicator
- **Support System**: Ticketing with threaded replies, FAQ, direct messaging, callback requests
- **Manager Panel**: KYC approval, loan underwriting, account freeze/unfreeze, flagged transaction monitoring
- **Admin Panel**: Employee management, global interest rate configuration, audit logs, announcements

## Setup Instructions

### Prerequisites
- .NET 10 SDK
- SQL Server (LocalDB or full instance)

### Steps

1. **Clone the repository**

2. **Configure the database connection** in `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=YOUR_SERVER;Database=NeonBankingDB;Trusted_Connection=True;TrustServerCertificate=True"
   }
   ```

3. **Apply database migrations**:
   ```bash
   dotnet ef database update
   ```

4. **Run the application**:
   ```bash
   dotnet run
   ```

5. **Create an Admin account** — register normally, then manually update the `Role` column in the `Users` table to `Admin`:
   ```sql
   UPDATE Users SET Role = 'Admin' WHERE Email = 'your@email.com'
   ```

6. Use the Admin panel to create Manager accounts.

## Default Login Flow
- Register as Customer → Submit KYC → Manager approves → Full access
- Admin/Manager accounts must be created via Admin Panel or direct DB update

## Technology Stack
- ASP.NET Core 10 MVC
- Entity Framework Core 10 (SQL Server, Code-First)
- Bootstrap 5.3 + Bootstrap Icons
- Chart.js (analytics)
- Cookie Authentication
