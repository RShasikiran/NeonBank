<div align="center">

# 🏦 NeonBank

### A Full-Featured Banking System built with ASP.NET Core 10 MVC

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-48.5%25-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![EF Core](https://img.shields.io/badge/EF%20Core-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://docs.microsoft.com/en-us/ef/core/)
[![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white)](https://getbootstrap.com/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/en-us/sql-server)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](https://opensource.org/licenses/MIT)

<br/>

> **NeonBank** is a production-grade banking web application with a full customer portal, manager workflows, and admin controls — built on **ASP.NET Core 10 MVC**, **Entity Framework Core (Code-First)**, and **Bootstrap 5.3**.

<br/>

[🚀 Getting Started](#-setup--installation) · [✨ Features](#-features) · [🗂️ Project Structure](#️-project-structure) · [👤 User Roles](#-user-roles--access) · [🛠️ Tech Stack](#️-tech-stack)

</div>

---

## ✨ Features

### 🔐 Authentication & Security
- Cookie-based authentication with **8-hour session expiry**
- Role-based access control — **Customer**, **Manager**, **Admin**
- Session support for flash messages
- Secure login/logout flow with access-denied handling

### 🏠 Customer Portal
- **Dashboard** — account overview, balance summary, recent transactions
- **Fund Transfers** — transfer between accounts and to saved beneficiaries
- **Beneficiary Management** — add, edit, and remove payees
- **Transaction History** — paginated, filterable transaction records

### 💰 Deposits
- **Fixed Deposits (FD)** — open FDs with configurable tenure and interest
- **Recurring Deposits (RD)** — set monthly contributions with auto interest calculations
- Interest calculation engine built-in

### 🏛️ Loans
- **Loan Application** — apply for personal/home loans online
- **EMI Calculator** — real-time EMI breakdown
- **Repayment Schedule** — amortisation table view
- **Online EMI Payments** — pay EMIs directly from the portal

### 🪪 KYC Verification
- Identity document upload by customer (`wwwroot/kyc-uploads/`)
- Manager review & approval/rejection workflow
- Status tracking visible to customer

### 📋 Cheque Services
- Request a new cheque book
- Stop cheque on specific cheque numbers

### 📊 Spending Analytics
- **30-day spending overview** powered by Chart.js
- **Category breakdown** — visualise where money goes
- **Credit score indicator** — gamified financial health metric

### 🎧 Support System
- **Ticket creation** with threaded reply support
- **FAQ section** for self-service
- **Direct messaging** with bank staff
- **Callback request** — schedule a call with support

### 👔 Manager Panel
- KYC approval / rejection with notes
- Loan underwriting — approve or decline applications
- Account freeze / unfreeze
- Flagged transaction monitoring and review

### ⚙️ Admin Panel
- Employee (Manager) account creation & management
- Global interest rate configuration
- Audit logs — full trail of system activity
- Announcements broadcast to users

---

## 🛠️ Tech Stack

| Layer | Technology |
|---|---|
| 🖥️ **Framework** | ASP.NET Core 10 MVC |
| 🗄️ **ORM** | Entity Framework Core 10 (Code-First, SQL Server) |
| 🎨 **Frontend** | Bootstrap 5.3 + Bootstrap Icons |
| 📈 **Charts** | Chart.js |
| 🔒 **Auth** | Cookie Authentication (`NeonBank.Cookie`) |
| 🌐 **Languages** | C# (48.5%), HTML (49.8%), JavaScript (1.6%), CSS (0.1%) |

### NuGet Packages

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.3" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="10.0.3" />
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
│   ├── Customer/                 # Portal, Transfers, Deposits, Loans
│   ├── Manager/                  # KYC, Loan approval, Monitoring
│   └── Admin/                    # Employee mgmt, Rates, Audit
├── 📁 wwwroot/                   # Static assets
│   ├── css/
│   ├── js/
│   └── kyc-uploads/              # KYC document storage
├── ⚙️  Program.cs                # App bootstrap & middleware pipeline
├── ⚙️  appsettings.json          # Connection string & app config
└── 📄 NeonBank.csproj            # Project file (targets net10.0)
```

---

## 🚀 Setup & Installation

### Prerequisites

- ✅ [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- ✅ SQL Server — LocalDB or a full instance
- ✅ Visual Studio 2022+ or VS Code with C# extension

---

### 1️⃣ Clone the Repository

```bash
git clone https://github.com/RShasikiran/NeonBank.git
cd NeonBank
```

---

### 2️⃣ Configure the Database

Open `appsettings.json` and update the connection string to point to your SQL Server:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_SERVER;Database=NeonBankingDB;Trusted_Connection=True;TrustServerCertificate=True"
}
```

> 💡 For LocalDB, use: `Server=(localdb)\\mssqllocaldb;Database=NeonBankingDB;Trusted_Connection=True;TrustServerCertificate=True`

---

### 3️⃣ Apply Migrations

```bash
dotnet ef database update
```

This will create the `NeonBankingDB` database and all tables automatically.

---

### 4️⃣ Run the Application

```bash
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

| Role | How to Create | Access Level |
|---|---|---|
| 🧑 **Customer** | Self-register via portal | Dashboard, transfers, deposits, loans, support |
| 👔 **Manager** | Created by Admin via Admin Panel | KYC review, loan underwriting, account controls |
| ⚙️ **Admin** | Manual SQL update (first time only) | Full system access, employee management, audit logs |

### 🔄 Customer Onboarding Flow

```
📝 Register
    ↓
📁 Submit KYC Documents
    ↓
👔 Manager Reviews & Approves KYC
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

<div align="center">

Made with ❤️ by [RShasikiran](https://github.com/RShasikiran)

⭐ If you found this project useful, consider giving it a star!

</div>
