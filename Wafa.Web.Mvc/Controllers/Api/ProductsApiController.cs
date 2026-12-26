using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Models;
using Wafa.Data;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers.Api;

[ApiController]
[Route("api/products")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class ProductsApiController : ControllerBase
{
    private readonly WafaDbContext _db;
    private readonly IPricingService _pricingService;

    public ProductsApiController(WafaDbContext db, IPricingService pricingService)
    {
        _db = db;
        _pricingService = pricingService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? q)
    {
        var query = _db.Products.Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || (p.Sku != null && p.Sku.ToLower().Contains(term)));
        }

        var list = await query.OrderBy(p => p.Name).Select(p => new
        {
            p.Id,
            p.Name,
            p.Sku,
            p.Barcode,
            BuyingUnit = p.BuyingUnit.ToString(),
            p.BuyingPrice,
            p.CostPerUnit,
            p.SellingPrice,
            p.CurrentStock,
            p.MinimumStockLevel
        }).ToListAsync();

        return Ok(list);
    }

    [HttpPost("calculate-price")]
    public IActionResult CalculatePrice([FromBody] PriceCalculationRequest request)
        => Ok(_pricingService.Calculate(request));
}
