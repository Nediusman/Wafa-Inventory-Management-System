using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Data;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers;

[Authorize]
public class SalesController : Controller
{
    private readonly WafaDbContext _db;
    private readonly ISalesService _salesService;
    private readonly IReportService _reportService;

    public SalesController(WafaDbContext db, ISalesService salesService, IReportService reportService)
    {
        _db = db;
        _salesService = salesService;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Products = await _db.Products
            .Where(p => p.IsActive && p.CurrentStock > 0)
            .OrderBy(p => p.Name)
            .ToListAsync();
        ViewBag.Customers = await _db.Customers.OrderBy(c => c.FullName).ToListAsync();
        ViewBag.RecentSales = await _db.Sales
            .Include(s => s.Customer)
            .OrderByDescending(s => s.SaleDate)
            .Take(15)
            .ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Complete([FromBody] CreateSaleRequest request)
    {
        try
        {
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
                request.UserId = uid;

            var sale = await _salesService.CompleteSaleAsync(request);
            return Json(new { success = true, saleId = sale.Id, receiptNumber = sale.ReceiptNumber, totalAmount = sale.TotalAmount });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Receipt(int id)
    {
        var sale = await _db.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sale is null) return NotFound();

        var settings = await _db.Settings.ToDictionaryAsync(s => s.Key, s => s.Value);
        string shopName = settings.GetValueOrDefault("ShopName", "Wafa General Trading");
        string shopPhone = settings.GetValueOrDefault("ShopPhone", "+251-911-000000");
        string shopAddr = settings.GetValueOrDefault("ShopAddress", "Addis Ababa, Ethiopia");

        ViewBag.EscPosReceipt = _reportService.GenerateEscPosReceipt(sale, shopName, shopPhone, shopAddr);
        ViewBag.ShopName = shopName;
        return View(sale);
    }
}
