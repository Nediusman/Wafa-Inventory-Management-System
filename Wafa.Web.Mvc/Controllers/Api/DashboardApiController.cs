using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers.Api;

[ApiController]
[Route("api/dashboard")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class DashboardApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public DashboardApiController(IReportService reportService) => _reportService = reportService;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _reportService.GetDashboardInsightsAsync());
}
