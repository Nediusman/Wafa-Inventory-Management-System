using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Core.Enums;
using Wafa.Data;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers;

[Authorize]
public class ProductsController : Controller
{
    private readonly WafaDbContext _db;
    private readonly IInventoryService _inventoryService;
    private readonly IReportService _reportService;
    private readonly IPricingService _pricingService;

    public ProductsController(WafaDbContext db, IInventoryService inventoryService, IReportService reportService, IPricingService pricingService)
    {
        _db = db;
        _inventoryService = inventoryService;
        _reportService = reportService;
        _pricingService = pricingService;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.Products.Include(p => p.Category).Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || (p.Sku != null && p.Sku.ToLower().Contains(term)));
        }

        ViewBag.Query = q;
        var products = await query.OrderBy(p => p.Name).ToListAsync();
        return View(products);
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q)
    {
        var query = _db.Products.Include(p => p.Category).Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || (p.Sku != null && p.Sku.ToLower().Contains(term)));
        }

        var items = await query.OrderBy(p => p.Name).Take(50).Select(p => new
        {
            p.Id,
            p.Name,
            p.Sku,
            Category = p.Category != null ? p.Category.Name : "-",
            BuyingUnit = p.BuyingUnit.ToString(),
            p.CostPerUnit,
            p.SellingPrice,
            p.CurrentStock,
            p.MinimumStockLevel,
            p.SellingUnitName,
            IsLowStock = p.CurrentStock <= p.MinimumStockLevel
        }).ToListAsync();

        return Json(items);
    }

    [HttpGet]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> Create()
    {
        var cats = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
        ViewBag.Categories = new SelectList(cats, "Id", "Name");
        ViewBag.CategoryList = cats;
        ViewBag.ExistingProducts = await _db.Products.Where(p => p.IsActive).OrderBy(p => p.Name).ToListAsync();
        return View(new Product { VatPercentage = 15m, ProfitPercentage = 20m, MinimumStockLevel = 5m });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> Create(Product product, decimal cartonExpenses = 0m)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = new SelectList(await _db.Categories.ToListAsync(), "Id", "Name", product.CategoryId);
            return View(product);
        }

        int unitsPerBulk = product.UnitsPerBulkPackage <= 0 ? 1 : product.UnitsPerBulkPackage;
        product.UnitsPerBulkPackage = unitsPerBulk;
        decimal bulkQty = product.CurrentStock > 0 ? product.CurrentStock : 1m;

        var calc = _pricingService.Calculate(new Wafa.Core.Models.PriceCalculationRequest
        {
            BuyingPrice = product.BuyingPrice,
            Quantity = bulkQty,
            UnitsPerBulkPackage = unitsPerBulk,
            OtherExpenses = cartonExpenses,
            VatPercentage = product.VatPercentage,
            ProfitPercentage = product.ProfitPercentage,
            ManualSellingPrice = product.SellingPrice > 0 ? product.SellingPrice : null
        });

        product.CostPerUnit = calc.CostPerUnit;
        product.RecommendedSellingPrice = calc.RecommendedSellingPrice;
        if (product.SellingPrice <= 0)
        {
            product.SellingPrice = calc.RecommendedSellingPrice;
        }
        if (product.CurrentStock > 0 && unitsPerBulk > 1)
        {
            product.CurrentStock = product.CurrentStock * unitsPerBulk;
        }

        product.CreatedAt = DateTime.UtcNow;
        product.UpdatedAt = DateTime.UtcNow;
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        if (product.CurrentStock > 0)
        {
            _db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                MovementType = StockMovementType.Purchase,
                QuantityChange = product.CurrentStock,
                StockAfter = product.CurrentStock,
                Reference = "INIT",
                Notes = unitsPerBulk > 1 ? $"Initial stock ({bulkQty:0.##} bulk x {unitsPerBulk} {product.SellingUnitName})" : "Initial stock"
            });
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();
        ViewBag.Categories = new SelectList(await _db.Categories.ToListAsync(), "Id", "Name", product.CategoryId);
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> Edit(int id, Product updated)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        product.Name = updated.Name;
        product.Sku = updated.Sku;
        product.Barcode = updated.Barcode;
        product.CategoryId = updated.CategoryId;
        product.BuyingUnit = updated.BuyingUnit;
        product.UnitsPerBulkPackage = updated.UnitsPerBulkPackage <= 0 ? 1 : updated.UnitsPerBulkPackage;
        product.SellingUnitName = string.IsNullOrWhiteSpace(updated.SellingUnitName) ? "Piece" : updated.SellingUnitName;
        product.BuyingPrice = updated.BuyingPrice;
        product.CostPerUnit = updated.CostPerUnit;
        product.RecommendedSellingPrice = updated.RecommendedSellingPrice;
        product.SellingPrice = updated.SellingPrice;
        product.VatPercentage = updated.VatPercentage;
        product.ProfitPercentage = updated.ProfitPercentage;
        product.MinimumStockLevel = updated.MinimumStockLevel;
        product.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> AdjustStock(int id, decimal delta, string? notes)
    {
        try
        {
            await _inventoryService.AdjustStockAsync(id, delta, StockMovementType.Adjustment, "MANUAL", notes ?? "Manual adjustment");
            TempData["Success"] = "Stock updated.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    public record QuickStockAdjustInput(int ProductId, decimal Delta, string? Notes);

    [HttpPost]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> AdjustStockJson([FromBody] QuickStockAdjustInput input)
    {
        try
        {
            var product = await _inventoryService.AdjustStockAsync(
                input.ProductId,
                input.Delta,
                StockMovementType.Adjustment,
                "QUICK",
                input.Notes ?? "Quick adjustment");
            return Json(new
            {
                success = true,
                product.Id,
                product.CurrentStock,
                product.MinimumStockLevel,
                isLowStock = product.CurrentStock <= product.MinimumStockLevel
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Owner")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product != null)
        {
            product.IsActive = false;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> PriceLabel(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        var shopName = (await _db.Settings.FirstOrDefaultAsync(s => s.Key == "ShopName"))?.Value ?? "Wafa Shop";
        ViewBag.EscPosLabel = _reportService.GenerateEscPosPriceLabel(product, shopName);
        return View(product);
    }

    [HttpGet]
    public async Task<IActionResult> Movements(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        var movements = await _db.StockMovements
            .Where(m => m.ProductId == id)
            .OrderByDescending(m => m.CreatedAt)
            .Take(100)
            .ToListAsync();

        ViewBag.Product = product;
        return View(movements);
    }
}
