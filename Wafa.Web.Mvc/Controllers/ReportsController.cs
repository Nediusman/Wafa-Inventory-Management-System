using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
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
        return View(report);
    }
}
