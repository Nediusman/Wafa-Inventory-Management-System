using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IReportService _reportService;

    public HomeController(IReportService reportService)
    {
        _reportService = reportService;
    }

    public async Task<IActionResult> Index()
    {
        var insights = await _reportService.GetDashboardInsightsAsync();
        return View(insights);
    }

    [HttpGet]
    public async Task<IActionResult> InsightsJson()
    {
        var insights = await _reportService.GetDashboardInsightsAsync();
        return Json(insights);
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
