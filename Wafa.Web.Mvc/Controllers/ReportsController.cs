using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Data;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly IReportService _reportService;
    private readonly WafaDbContext _db;

    public ReportsController(IReportService reportService, WafaDbContext db)
    {
        _reportService = reportService;
        _db = db;
    }

    public async Task<IActionResult> Index(string period = "daily")
    {
        var now = DateTime.UtcNow;
        DateTime start;
        string label;

        switch (period.ToLowerInvariant())
        {
            case "weekly":
                start = now.Date.AddDays(-6);
                label = "Weekly Report (Last 7 Days)";
                break;
            case "monthly":
                start = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                label = $"Monthly Report ({now:MMMM yyyy})";
                break;
            default:
                start = now.Date;
                label = $"Daily Report ({now:yyyy-MM-dd})";
                break;
        }

        ViewBag.Period = period;
        var report = await _reportService.GetSalesReportAsync(start, now, label);
        var expenses = (await _db.Expenses
            .Where(e => e.ExpenseDate >= start && e.ExpenseDate <= now)
            .Select(e => e.Amount)
            .ToListAsync()).Sum();
        ViewBag.OperationalExpenses = expenses;
        ViewBag.NetProfit = report.EstimatedProfit - expenses;
        return View(report);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(string period = "daily")
    {
        var now = DateTime.UtcNow;
        var start = period.ToLowerInvariant() switch
        {
            "weekly" => now.Date.AddDays(-6),
            "monthly" => new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc),
            _ => now.Date
        };

        var report = await _reportService.GetSalesReportAsync(start, now, period);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Product,QuantitySold,RevenueETB,ProfitETB");
        foreach (var item in report.ProductBreakdown)
        {
            sb.AppendLine($"\"{item.ProductName.Replace("\"", "\"\"")}\",{item.QuantitySold:0.##},{item.Revenue:0.00},{item.Profit:0.00}");
        }

        return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"wafa_sales_{period}_{now:yyyyMMdd}.csv");
    }
}
