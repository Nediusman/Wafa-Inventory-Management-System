using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Models;
using Wafa.Data;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers;

[Authorize]
public class PricingController : Controller
{
    private readonly IPricingService _pricingService;
    private readonly IInventoryService _inventoryService;
    private readonly WafaDbContext _db;

    public PricingController(IPricingService pricingService, IInventoryService inventoryService, WafaDbContext db)
    {
        _pricingService = pricingService;
        _inventoryService = inventoryService;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? productId)
    {
        var products = await _db.Products.Where(p => p.IsActive).OrderBy(p => p.Name).ToListAsync();
        ViewBag.Products = new SelectList(products, "Id", "Name", productId);

        var model = new PriceCalculationRequest
        {
            Quantity = 10m,
            BuyingPrice = 100m,
            VatPercentage = 15m,
            ProfitPercentage = 20m
        };

        if (productId.HasValue)
        {
            var prod = products.FirstOrDefault(p => p.Id == productId.Value);
            if (prod != null)
            {
                model.BuyingPrice = prod.BuyingPrice;
                model.UnitsPerBulkPackage = prod.UnitsPerBulkPackage > 0 ? prod.UnitsPerBulkPackage : 1;
                model.VatPercentage = prod.VatPercentage;
                model.ProfitPercentage = prod.ProfitPercentage;
                ViewBag.BuyingUnit = prod.BuyingUnit.ToString();
                ViewBag.SellingUnitName = prod.SellingUnitName;
            }
        }

        ViewBag.SelectedProductId = productId;
        ViewBag.Result = _pricingService.Calculate(model);
        return View(model);
    }

    [HttpPost]
    public IActionResult Calculate([FromBody] PriceCalculationRequest request)
    {
        var result = _pricingService.Calculate(request);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> ApplyToProduct(int productId, PriceCalculationRequest request, string? notes)
    {
        await _inventoryService.RecordPurchaseAndPricingAsync(productId, request, updateProductSellingPrice: true, notes);
        TempData["Success"] = "Purchase cost recorded and product price & stock updated!";
        return RedirectToAction("Index", "Products");
    }
}
