# Wafa Inventory Management System

ASP.NET Core 6 MVC + JWT Web API solution for Ethiopian SMEs, built with an **event-driven programming model** in C#.

## Solution Structure
- **`Wafa.Core`**: Domain entities (`Product`, `PurchaseCostEntry`, `StockMovement`, `Customer`, `Sale`, `SaleItem`, `CreditTransaction`, `SyncQueueItem`, `User`, `Setting`), DTOs, and domain events (`StockChangedEventArgs`, `LowStockDetectedEventArgs`, `OutOfStockEventArgs`, `SaleCompletedEventArgs`, `CreditOverdueEventArgs`, `IEventBus`).
- **`Wafa.Data`**: EF Core `WafaDbContext` (SQLite default for offline/local shop PCs, switchable to SQL Server via `DatabaseProvider` in `appsettings.json`) and `DbInitializer` with PBKDF2 password hashing and sample Ethiopian SME seed data.
- **`Wafa.Services`**: `InMemoryEventBus` (C# `EventHandler<T>` pub/sub), `PricingService`, `InventoryService`, `CreditService`, `SalesService`, `ReportService` (including Equb daily saving recommendations and ESC/POS thermal receipt/label formatting), and `AuthService`.
- **`Wafa.Web.Mvc`**: Responsive Bootstrap 5 MVC UI with event-driven AJAX (`fetch`), JWT-secured Web API (`/api/*`) for the `.NET MAUI` mobile app, `OverdueAndStockMonitorService` background worker, and `.resx` localization (`en`, `om`, `am`).
- **`Wafa.Tests`**: xUnit tests covering pricing calculations, stock/low-stock/out-of-stock events, credit/cash sales, partial/full credit payments, and overdue credit detection.

## Running & Testing
```bash
dotnet test Wafa.Tests/Wafa.Tests.csproj
dotnet run --project Wafa.Web.Mvc/Wafa.Web.Mvc.csproj
```

## Demo Accounts
- **Owner**: `owner` / `Wafa@123`
- **Manager**: `manager` / `Manager@123`
- **Cashier**: `cashier` / `Cashier@123`
# Wafa-Inventory-Management-System
