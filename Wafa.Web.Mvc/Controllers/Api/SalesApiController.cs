using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Data;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers.Api;

[ApiController]
[Route("api/sales")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class SalesApiController : ControllerBase
{
    private readonly WafaDbContext _db;
    private readonly ISalesService _salesService;

    public SalesApiController(WafaDbContext db, ISalesService salesService)
    {
        _db = db;
        _salesService = salesService;
    }

    [HttpGet]
    public async Task<IActionResult> GetRecent()
    {
        var sales = await _db.Sales
            .OrderByDescending(s => s.SaleDate)
            .Take(30)
            .Select(s => new
            {
                s.Id,
                s.ReceiptNumber,
                s.SaleDate,
                PaymentType = s.PaymentType.ToString(),
                s.TotalAmount,
                s.EstimatedProfit,
                s.AmountPaid
            })
            .ToListAsync();

        return Ok(sales);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSaleRequest request)
    {
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
            request.UserId = uid;

        var sale = await _salesService.CompleteSaleAsync(request);
        return Ok(new { sale.Id, sale.ReceiptNumber, sale.TotalAmount, sale.EstimatedProfit });
    }
}
