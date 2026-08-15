# 🏦 NeonBank

### A Full-Featured Banking System built with ASP.NET Core 10 MVC

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/) [![C#](https://img.shields.io/badge/C%23-48.5%25-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/csharp/) [![EF Core](https://img.shields.io/badge/EF%20Core-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://docs.microsoft.com/en-us/ef/core/) [![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white)](https://getbootstrap.com/) [![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/en-us/sql-server) [![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](https://opensource.org/licenses/MIT)

> **NeonBank** is a production-grade banking web application with a full customer portal, manager workflows, and admin controls — built on **ASP.NET Core 10 MVC**, **Entity Framework Core (Code-First)**, and **Bootstrap 5.3**.

[🚀 Getting Started](#-setup--installation) · [✨ Features](#-features) · [🗂️ Project Structure](#️-project-structure) · [👤 User Roles](#-user-roles--access) · [🛠️ Tech Stack](#️-tech-stack)

---

## ✨ Features

### 🔐 Authentication & Security

- **BCrypt-hashed passwords** — no password is ever stored or compared in plaintext
- **4-6 digit transaction PIN** (BCrypt-hashed) required on every fund transfer, separate from the login password
- Cookie-based authentication with **8-hour session expiry**
- Role-based access control — **Customer**, **Manager**, **Admin**
- Server-side ownership checks on customer resources (support tickets, transactions, loans) to prevent cross-account access
- Database transactions wrap every balance-changing operation (transfers, EMI payments, FD/RD creation) to prevent race conditions
- KYC document uploads are validated by file type and size before being stored
- Secure login/logout flow with access-denied handling

### 🏠 Customer Portal

- **Dashboard** — account overview, balance summary, recent transactions
- **Fund Transfers** — PIN-protected transfers between accounts and to saved beneficiaries
- **Beneficiary Management** — add, edit, and remove payees
- **Transaction History** — paginated, filterable transaction records

### 💰 Deposits

- **Fixed Deposits (FD)** — open FDs with configurable tenure; interest rate is looked up server-side from the bank's official rate table, not client-supplied
- **Recurring Deposits (RD)** — set monthly contributions with auto interest calculations
- Interest calculation engine built-in

### 🏛️ Loans

- **Loan Application** — apply for personal/home loans online
- **EMI Calculator** — real-time EMI breakdown
- **Repayment Schedule** — amortisation table view
- **Online EMI Payments** — pay EMIs directly from the portal
- **Credit score** calculated from real account activity — on-time repayment ratio, active FD/RD holdings, balance tier, and loan history (not randomized)

### 🪪 KYC Verification

- Identity document upload by customer, validated for file type/size (`wwwroot/kyc-uploads/`)
- Manager review & approval/rejection workflow
- Status tracking visible to customer

### 📋 Cheque Services

- Request a new cheque book
- Stop cheque on specific cheque numbers

### 📊 Spending Analytics

- **30-day spending overview** powered by Chart.js
- **Category breakdown** — visualise where money goes
- **Credit score indicator** — based on real repayment and savings behaviour

### 🎧 Support System

- **Ticket creation** with threaded reply support, restricted to the ticket's owner or bank staff
- **FAQ section** for self-service
- **Direct messaging** with bank staff
- **Callback request** — schedule a call with support

### 👔 Manager Panel

- KYC approval / rejection with notes
- Loan underwriting — approve or decline applications
- Account freeze / unfreeze
- **Transaction PIN reset** — clears a customer's PIN, forcing them to set a new one on their next transfer
- Flagged transaction monitoring and review
- Paginated ticket queue and account list

### ⚙️ Admin Panel

- Employee (Manager) account creation & management
- Global interest rate configuration
- Paginated audit logs — full trail of system activity
- Announcements broadcast to users

---

## 🛠️ Tech Stack

| Layer            | Technology                                              |
| ---------------- | ------------------------------------------------------- |
| 🖥️ **Framework** | ASP.NET Core 10 MVC                                     |
| 🗄️ **ORM**       | Entity Framework Core 10 (Code-First, SQL Server)       |
| 🎨 **Frontend**   | Bootstrap 5.3 + Bootstrap Icons                         |
| 📈 **Charts**     | Chart.js                                                |
| 🔒 **Auth**       | Cookie Authentication + BCrypt password/PIN hashing      |
| 🌐 **Languages**  | C#, HTML, JavaScript, CSS                                |

### NuGet Packages

```
<PackageReference Include="BCrypt.Net-Next" Version="4.2.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.10" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="10.0.10" />
<PackageReference Include="Microsoft.VisualStudio.Web.CodeGeneration.Design" Version="10.0.2" />
```

---

## 🗂️ Project Structure

```
NeonBank/
├── 📁 Controllers/               # MVC Controllers for all roles
├── 📁 Data/                      # ApplicationDbContext (EF Core)
├── 📁 Migrations/                # Code-First DB migrations
├── 📁 Models/                    # Entity models & view models
├── 📁 Views/                     # Razor views per controller
│   ├── Account/                  # Login, Register
│   └── Banking/                  # Dashboard, transfers, deposits, loans, manager/admin panels
├── 📁 wwwroot/                   # Static assets
│   ├── css/
│   ├── js/
│   └── kyc-uploads/              # KYC document storage (gitignored — never committed)
├── ⚙️  Program.cs                # App bootstrap & middleware pipeline
├── ⚙️  appsettings.json          # Connection string & app config (gitignored — never committed)
└── 📄 NeonBank.csproj            # Project file (targets net10.0)
```

> **Note:** `appsettings.json`, `bin/`, `obj/`, and `.vs/` are intentionally excluded from this repository via `.gitignore`. You'll need to create your own `appsettings.json` locally — see setup below.

---

## 🚀 Setup & Installation

### Prerequisites

- ✅ [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- ✅ SQL Server — LocalDB, SQL Server Express, or a full instance
- ✅ Visual Studio 2022+ or VS Code with C# extension

---

### 1️⃣ Clone the Repository

```
git clone https://github.com/RShasikiran/NeonBank.git
cd NeonBank
```

---

### 2️⃣ Create Your `appsettings.json`

This file is not included in the repo (it's gitignored to keep connection strings out of version control). Create it yourself in the project root:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=NeonBankingDB;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

> 💡 For LocalDB, use: `Server=(localdb)\\mssqllocaldb;Database=NeonBankingDB;Trusted_Connection=True;TrustServerCertificate=True`
> 💡 For SQL Server Express, use your actual instance name, e.g. `Server=localhost\\SQLEXPRESS;...`

---

### 3️⃣ Restore Packages & Apply Migrations

```
dotnet restore
dotnet ef database update
```

This will create the `NeonBankingDB` database and all tables automatically.

---

### 4️⃣ Run the Application

```
dotnet run
```

The app will be available at `https://localhost:5001` (or the port shown in your terminal).

---

### 5️⃣ Bootstrap the First Admin Account

Register an account normally through the UI, then promote it to Admin via SQL:

```sql
UPDATE Users
SET Role = 'Admin'
WHERE Email = 'your@email.com'
```

> ✅ After this one-time setup, use the **Admin Panel** to create Manager accounts — no more direct DB edits needed.

---

## 👤 User Roles & Access

| Role           | How to Create                       | Access Level                                        |
| -------------- | ------------------------------------ | ---------------------------------------------------- |
| 🧑 **Customer** | Self-register via portal            | Dashboard, transfers, deposits, loans, support       |
| 👔 **Manager**  | Created by Admin via Admin Panel    | KYC review, loan underwriting, account/PIN controls  |
| ⚙️ **Admin**    | Manual SQL update (first time only) | Full system access, employee management, audit logs  |

### 🔄 Customer Onboarding Flow

```
📝 Register
    ↓
📁 Submit KYC Documents
    ↓
👔 Manager Reviews & Approves KYC
    ↓
🔒 Set Transaction PIN (required before first transfer)
    ↓
🎉 Full Portal Access Unlocked
```

---

## 🔧 Middleware Pipeline

The app uses the following middleware order (from `Program.cs`):

```
HTTPS Redirection
    → Static Files
    → Routing
    → Session
    → Authentication   ← must come before Authorization
    → Authorization
    → Controller Routing (default: Account/Login)
```

---

## 🤝 Contributing

Contributions are welcome! Here's how to get started:

1. **Fork** the repository
2. **Create** a feature branch: `git checkout -b feature/your-feature-name`
3. **Commit** your changes: `git commit -m 'feat: add your feature'`
4. **Push** to the branch: `git push origin feature/your-feature-name`
5. **Open a Pull Request** and describe your changes

Please follow conventional commit messages and ensure the project builds before submitting.

---

## 📄 License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.

---

Made with ❤️ by [RShasikiran](https://github.com/RShasikiran)

⭐ If you found this project useful, consider giving it a star!
