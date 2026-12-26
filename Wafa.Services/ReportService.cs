using System.Text;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Core.Enums;
using Wafa.Core.Events;
using Wafa.Core.Models;
using Wafa.Data;

namespace Wafa.Services;

public interface IReportService
{
    Task<DashboardInsightsDto> GetDashboardInsightsAsync();
    Task<SalesReportDto> GetSalesReportAsync(DateTime startDate, DateTime endDate, string periodLabel);
    string GenerateEscPosReceipt(Sale sale, string shopName, string shopPhone, string shopAddress);
    string GenerateEscPosPriceLabel(Product product, string shopName);
}

public class ReportService : IReportService
{
    private readonly WafaDbContext _db;
    private readonly IEventBus _eventBus;

    public ReportService(WafaDbContext db, IEventBus eventBus)
    {
        _db = db;
        _eventBus = eventBus;
    }

    public async Task<DashboardInsightsDto> GetDashboardInsightsAsync()
    {
        var todayStart = DateTime.UtcNow.Date;
        var monthStart = new DateTime(todayStart.Year, todayStart.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var equbSetting = await _db.Settings.FirstOrDefaultAsync(s => s.Key == "EqubSavingPercent");
        decimal equbPercent = decimal.TryParse(equbSetting?.Value, out var parsed) ? parsed : 15m;

        var todaySales = await _db.Sales
            .Where(s => s.SaleDate >= todayStart)
            .ToListAsync();

        var monthSales = await _db.Sales
            .Where(s => s.SaleDate >= monthStart)
            .ToListAsync();

        var products = await _db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .ToListAsync();

        decimal inventoryValue = products.Sum(p => p.CurrentStock * p.CostPerUnit);
        var categoryBreakdown = products
            .GroupBy(p => p.Category?.Name ?? "Uncategorized")
            .Select(g => new CategoryValuePoint
            {
                CategoryName = g.Key,
                InventoryValue = Math.Round(g.Sum(p => p.CurrentStock * p.CostPerUnit), 2),
                ProductCount = g.Count()
            })
            .OrderByDescending(c => c.InventoryValue)
            .ToList();
        decimal totalCredit = (await _db.Customers.Select(c => c.CurrentBalance).ToListAsync()).Sum();

        var saleItemsLast30Days = await _db.SaleItems
            .Include(si => si.Product)
            .Include(si => si.Sale)
            .Where(si => si.Sale != null && si.Sale.SaleDate >= todayStart.AddDays(-30))
            .ToListAsync();

        var grouped = saleItemsLast30Days
            .GroupBy(si => si.ProductId)
            .Select(g => new ProductSalesSummary
            {
                ProductId = g.Key,
                ProductName = g.First().Product?.Name ?? $"Product #{g.Key}",
                QuantitySold = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.LineTotal),
                Profit = g.Sum(x => x.LineProfit),
                CurrentStock = g.First().Product?.CurrentStock ?? 0m
            })
            .ToList();

        var topSelling = grouped.OrderByDescending(x => x.QuantitySold).Take(5).ToList();

        var soldIds = grouped.Select(x => x.ProductId).ToHashSet();
        var slowMoving = products
            .Where(p => !soldIds.Contains(p.Id))
            .Select(p => new ProductSalesSummary
            {
                ProductId = p.Id,
                ProductName = p.Name,
                QuantitySold = 0,
                Revenue = 0,
                Profit = 0,
                CurrentStock = p.CurrentStock
            })
            .Concat(grouped.OrderBy(x => x.QuantitySold))
            .Take(5)
            .ToList();

        var lowStockAlerts = products
            .Where(p => p.CurrentStock <= p.MinimumStockLevel)
            .OrderBy(p => p.CurrentStock)
            .Select(p => new LowStockAlert
            {
                ProductId = p.Id,
                ProductName = p.Name,
                CurrentStock = p.CurrentStock,
                MinimumStockLevel = p.MinimumStockLevel
            })
            .ToList();

        var now = DateTime.UtcNow;
        var overdueCredits = await _db.Customers
            .Where(c => c.CurrentBalance > 0)
            .Select(c => new
            {
                Customer = c,
                EarliestDue = c.CreditTransactions
                    .Where(t => t.TransactionType == CreditTransactionType.Debt && !t.IsSettled && t.DueDate.HasValue && t.DueDate.Value < now)
                    .OrderBy(t => t.DueDate)
                    .Select(t => t.DueDate)
                    .FirstOrDefault()
            })
            .Where(x => x.EarliestDue.HasValue)
            .ToListAsync();

        var overdueList = overdueCredits.Select(x => new OverdueCustomerAlert
        {
            CustomerId = x.Customer.Id,
            CustomerName = x.Customer.FullName,
            Phone = x.Customer.Phone,
            CurrentBalance = x.Customer.CurrentBalance,
            EarliestDueDate = x.EarliestDue!.Value,
            DaysOverdue = Math.Max(1, (int)(now - x.EarliestDue.Value).TotalDays)
        }).ToList();

        decimal todayProfit = todaySales.Sum(s => s.EstimatedProfit);
        decimal avgDailyProfit = monthSales.Count > 0
            ? monthSales.Sum(s => s.EstimatedProfit) / Math.Max(1, DateTime.UtcNow.Day)
            : todayProfit;

        decimal recommendedEqub = Math.Round(Math.Max(0m, avgDailyProfit) * (equbPercent / 100m), 2, MidpointRounding.AwayFromZero);

        var sevenDaysAgo = todayStart.AddDays(-6);
        var weekSales = await _db.Sales
            .Where(s => s.SaleDate >= sevenDaysAgo)
            .ToListAsync();

        var trend = Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var day = sevenDaysAgo.AddDays(offset);
                var daySales = weekSales.Where(s => s.SaleDate.Date == day).ToList();
                return new DailyTrendPoint
                {
                    DateLabel = day.ToString("MMM dd"),
                    Revenue = daySales.Sum(s => s.TotalAmount),
                    Profit = daySales.Sum(s => s.EstimatedProfit)
                };
            })
            .ToList();

        return new DashboardInsightsDto
        {
            TodayRevenue = todaySales.Sum(s => s.TotalAmount),
            TodayEstimatedProfit = todayProfit,
            TodaySalesCount = todaySales.Count,
            MonthlyRevenue = monthSales.Sum(s => s.TotalAmount),
            MonthlyEstimatedProfit = monthSales.Sum(s => s.EstimatedProfit),
            TotalInventoryValue = Math.Round(inventoryValue, 2),
            TotalCustomerCredit = totalCredit,
            RecommendedDailyEqubSaving = recommendedEqub,
            EqubSavingPercent = equbPercent,
            Last7DaysTrend = trend,
            CategoryBreakdown = categoryBreakdown,
            TopSellingProducts = topSelling,
            SlowMovingProducts = slowMoving,
            LowStockAlerts = lowStockAlerts,
            OverdueCredits = overdueList,
            RecentEvents = _eventBus.GetRecentEventLog(15)
        };
    }

    public async Task<SalesReportDto> GetSalesReportAsync(DateTime startDate, DateTime endDate, string periodLabel)
    {
        var sales = await _db.Sales
            .Include(s => s.Items)
            .ThenInclude(i => i.Product)
            .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate)
            .ToListAsync();

        var equbSetting = await _db.Settings.FirstOrDefaultAsync(s => s.Key == "EqubSavingPercent");
        decimal equbPercent = decimal.TryParse(equbSetting?.Value, out var parsed) ? parsed : 15m;

        decimal totalProfit = sales.Sum(s => s.EstimatedProfit);
        var breakdown = sales
            .SelectMany(s => s.Items)
            .GroupBy(i => i.ProductId)
            .Select(g => new ProductSalesSummary
            {
                ProductId = g.Key,
                ProductName = g.First().Product?.Name ?? $"Product #{g.Key}",
                QuantitySold = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.LineTotal),
                Profit = g.Sum(x => x.LineProfit),
                CurrentStock = g.First().Product?.CurrentStock ?? 0m
            })
            .OrderByDescending(x => x.Revenue)
            .ToList();

        return new SalesReportDto
        {
            PeriodLabel = periodLabel,
            StartDate = startDate,
            EndDate = endDate,
            TotalTransactions = sales.Count,
            CashSalesTotal = sales.Where(s => s.PaymentType == PaymentType.Cash).Sum(s => s.TotalAmount),
            CreditSalesTotal = sales.Where(s => s.PaymentType == PaymentType.Credit).Sum(s => s.TotalAmount),
            TotalRevenue = sales.Sum(s => s.TotalAmount),
            TotalCost = sales.Sum(s => s.TotalCost),
            EstimatedProfit = totalProfit,
            RecommendedEqubContribution = Math.Round(Math.Max(0m, totalProfit) * (equbPercent / 100m), 2),
            ProductBreakdown = breakdown
        };
    }

    public string GenerateEscPosReceipt(Sale sale, string shopName, string shopPhone, string shopAddress)
    {
        var sb = new StringBuilder();
        sb.AppendLine("================================");
        sb.AppendLine(shopName.ToUpperInvariant());
        sb.AppendLine(shopAddress);
        sb.AppendLine($"Tel: {shopPhone}");
        sb.AppendLine("--------------------------------");
        sb.AppendLine($"Receipt: {sale.ReceiptNumber}");
        sb.AppendLine($"Date:    {sale.SaleDate:yyyy-MM-dd HH:mm}");
        sb.AppendLine($"Type:    {sale.PaymentType}");
        if (sale.Customer != null)
            sb.AppendLine($"Cust:    {sale.Customer.FullName}");
        sb.AppendLine("--------------------------------");
        foreach (var item in sale.Items)
        {
            string name = item.Product?.Name ?? $"Item #{item.ProductId}";
            if (name.Length > 20) name = name[..20];
            sb.AppendLine($"{name}");
            sb.AppendLine($"  {item.Quantity:0.##} x {item.UnitPrice:N2} = {item.LineTotal,10:N2}");
        }
        sb.AppendLine("--------------------------------");
        sb.AppendLine($"Subtotal:  {sale.Subtotal,18:N2} ETB");
        sb.AppendLine($"VAT:       {sale.VatAmount,18:N2} ETB");
        sb.AppendLine($"TOTAL:     {sale.TotalAmount,18:N2} ETB");
        sb.AppendLine($"Paid:      {sale.AmountPaid,18:N2} ETB");
        if (sale.TotalAmount > sale.AmountPaid)
            sb.AppendLine($"Balance:   {(sale.TotalAmount - sale.AmountPaid),18:N2} ETB");
        sb.AppendLine("================================");
        sb.AppendLine("   Thank you for your business! ");
        sb.AppendLine("      Wafa Inventory System     ");
        sb.AppendLine("================================");
        return sb.ToString();
    }

    public string GenerateEscPosPriceLabel(Product product, string shopName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("------------------------");
        sb.AppendLine(shopName);
        sb.AppendLine(product.Name);
        sb.AppendLine($"SKU: {product.Sku ?? "-"}");
        sb.AppendLine($"PRICE: {product.SellingPrice:N2} ETB");
        sb.AppendLine($"Unit:  {product.BuyingUnit}");
        sb.AppendLine("------------------------");
        return sb.ToString();
    }
}
