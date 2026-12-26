# Wafa Inventory Management System

**Wafa Inventory Management System** is a C# / ASP.NET Core 6 MVC + JWT Web API solution built with an **event-driven programming model** for small and medium-sized enterprises (SMEs) in Ethiopia. It is designed to run locally on a shop PC (offline-first with SQLite, or SQL Server) and be accessed from phones, tablets, or a `.NET MAUI` mobile companion app on the local network.

---

## Key Features

- **Event-Driven Cost & Price Calculator (`/Pricing`)**:
  - Automatically includes buying price plus **7 real-world expenses**: Transportation, Loading/Unloading, Packaging, Customs/Import, Storage, Labor, and Other expenses.
  - Computes **Total Cost**, **Cost Per Unit**, **VAT**, **Recommended Selling Price**, and **Expected Profit per Item** in real time via AJAX `input` events without full page reloads.
  - Supports manual selling price overrides and one-click purchase recording + stock/price updates.
- **Inventory & Stock Movement History (`/Products`)**:
  - Live product search (`input` -> `/Products/Search`), category management, minimum stock thresholds, and full audit history (`/Products/Movements`).
  - Automatic `StockChanged`, `LowStockDetected`, and `OutOfStock` domain events.
- **Point of Sale (POS) & Thermal Printing (`/Sales`)**:
  - Supports **Cash** and **Credit** sales, automatic stock deduction, profit calculation, and printable **ESC/POS 58mm/80mm thermal receipts** and **product price labels**.
- **Customer Credit & Equb Insights (`/Customers`, `/Home`)**:
  - Tracks customer credit limits, partial/full debt payments, and due dates.
  - Background monitor (`OverdueAndStockMonitorService`) periodically checks overdue debts (`CreditOverdue`) and low stock.
  - Calculates **Daily Equb Saving Recommendations** based on average daily profit.
- **Operational Expenses & Reports (`/Expenses`, `/Reports`)**:
  - Track shop rent, utilities, transport, and labor expenses.
  - Generate **Daily**, **Weekly**, and **Monthly** sales/profit reports with **Print/PDF** and **CSV export**.
- **Shop Settings & Backup (`/Settings`)**:
  - Configure shop details, default VAT %, and Equb %, and download one-click **SQLite `.db` backups**.
- **Multi-Language Support (`.resx`)**:
  - Built-in localization for **English (`en`)**, **Afaan Oromo (`om`)**, and **Amharic (`am`)**.
- **Mobile-Ready & JWT Web API (`/api/*`)**:
  - Responsive Bootstrap 5 UI with `manifest.json` ("Add to Home Screen" PWA support).
  - JWT-authenticated REST endpoints for `.NET MAUI` mobile clients, including offline `SyncQueue` batching.

---

## Architecture & Event-Driven Flow

```mermaid
flowchart LR
    UI["MVC Razor Views / Mobile App"] -->|AJAX / JWT API| Ctrl["Controllers & API"]
    Ctrl --> Svc["Business Services (Pricing, Inventory, Sales, Credit, Report)"]
    Svc -->|Publish EventHandler<T>| Bus["InMemoryEventBus"]
    Bus -->|StockChanged / LowStock / OutOfStock / SaleCompleted / CreditOverdue| Dash["Dashboard & Monitor"]
    Svc --> Data["WafaDbContext (EF Core: SQLite / SQL Server)"]
```

### Domain Events (`Wafa.Core/Events/DomainEvents.cs`)
| Event | Trigger | Subscribers / Effect |
| :--- | :--- | :--- |
| `StockChangedEventArgs` | Any purchase, sale, or manual adjustment | Logged to live event stream |
| `LowStockDetectedEventArgs` | Stock drops at or below `MinimumStockLevel` | Highlighted on Dashboard alerts |
| `OutOfStockEventArgs` | Stock reaches `0` | Critical out-of-stock alert |
| `SaleCompletedEventArgs` | POS sale completed | Updates insights & event log |
| `CreditOverdueEventArgs` | Scheduled check finds past-due unpaid debt | Surfaces overdue customer alert |

---

## Project Structure

- **`Wafa.Core`**: Entities, enums, DTOs, and domain event definitions.
- **`Wafa.Data`**: `WafaDbContext`, `PasswordHasher` (PBKDF2), and `DbInitializer` (seeds sample Ethiopian SME products, customers, and users).
- **`Wafa.Services`**: `InMemoryEventBus`, `PricingService`, `InventoryService`, `CreditService`, `SalesService`, `ReportService`, `AuthService`.
- **`Wafa.Web.Mvc`**: ASP.NET Core 6 MVC app, JWT Web API, `OverdueAndStockMonitorService`, localization `.resx` files, and Bootstrap 5 views.
- **`Wafa.Tests`**: xUnit test suite covering pricing math, domain events, sales, credit payments, and overdue detection.

---

## Mobile REST API Endpoints (`/api/*`)

Authenticate via `POST /api/auth/login` to obtain a Bearer JWT token:

- `POST /api/auth/login` — Issue JWT token (`username`, `password`)
- `GET /api/dashboard` — Today/monthly revenue, profit, Equb recommendation, alerts
- `GET /api/products?q=...` — Search active products
- `POST /api/products/calculate-price` — Real-time cost & selling price calculation
- `GET /api/sales` & `POST /api/sales` — List recent sales or complete a sale
- `GET /api/customers` & `POST /api/customers/{id}/payments` — Customer balances & payments
- `POST /api/sync` — Batch upload offline mobile `SyncQueue` records

---

## Getting Started

### Prerequisites
- [.NET 6.0 SDK](https://dotnet.microsoft.com/download/dotnet/6.0)

### Build & Run Tests
```bash
dotnet test Wafa.Tests/Wafa.Tests.csproj
```

### Run the Web Application
```bash
dotnet run --project Wafa.Web.Mvc/Wafa.Web.Mvc.csproj
```

### Demo Accounts (Seeded Automatically)
| Role | Username | Password |
| :--- | :--- | :--- |
| **Owner** | `owner` | `Wafa@123` |
| **Manager** | `manager` | `Manager@123` |
| **Cashier** | `cashier` | `Cashier@123` |

### Switching to SQL Server
In `Wafa.Web.Mvc/appsettings.json`, set `"DatabaseProvider": "SqlServer"`, update `ConnectionStrings:SqlServer`, and build with `-p:UseSqlServer=true -p:DefineConstants=USE_SQLSERVER`.
