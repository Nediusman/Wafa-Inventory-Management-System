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

    [HttpGet]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> BulkPurchase()
    {
        ViewBag.Products = await _db.Products.Where(p => p.IsActive).OrderBy(p => p.Name).ToListAsync();
        ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
        return View();
    }

    public class BulkPurchaseItemInput
    {
        public int? ProductId { get; set; }
        public string? NewProductName { get; set; }
        public int? CategoryId { get; set; }
        public Wafa.Core.Enums.BuyingUnit BuyingUnit { get; set; } = Wafa.Core.Enums.BuyingUnit.Carton;
        public int UnitsPerBulkPackage { get; set; } = 1;
        public string SellingUnitName { get; set; } = "Piece";
        public decimal Quantity { get; set; } = 1m;
        public decimal BuyingPrice { get; set; }
        public decimal VatPercentage { get; set; } = 15m;
        public decimal ProfitPercentage { get; set; } = 20m;
    }

    public class BulkPurchaseSubmitRequest
    {
        public decimal SharedTransport { get; set; }
        public decimal SharedLoading { get; set; }
        public decimal SharedOther { get; set; }
        public string? Notes { get; set; }
        public List<BulkPurchaseItemInput> Items { get; set; } = new();
    }

    [HttpPost]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> SubmitBulkPurchase([FromBody] BulkPurchaseSubmitRequest request)
    {
        if (request.Items == null || request.Items.Count == 0)
            return BadRequest(new { success = false, message = "Add at least one product row." });

        decimal totalShared = request.SharedTransport + request.SharedLoading + request.SharedOther;
        decimal totalBaseCost = request.Items.Sum(i => i.BuyingPrice * Math.Max(1m, i.Quantity));
        int defaultCatId = await _db.Categories.Select(c => c.Id).FirstOrDefaultAsync();

        int savedCount = 0;
        foreach (var item in request.Items)
        {
            if (item.BuyingPrice <= 0 || item.Quantity <= 0) continue;

            int productId;
            if (item.ProductId.HasValue && item.ProductId.Value > 0)
            {
                productId = item.ProductId.Value;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(item.NewProductName)) continue;
                var newProd = new Wafa.Core.Entities.Product
                {
                    Name = item.NewProductName.Trim(),
                    CategoryId = item.CategoryId ?? defaultCatId,
                    BuyingUnit = item.BuyingUnit,
                    UnitsPerBulkPackage = Math.Max(1, item.UnitsPerBulkPackage),
                    SellingUnitName = string.IsNullOrWhiteSpace(item.SellingUnitName) ? "Piece" : item.SellingUnitName.Trim(),
                    VatPercentage = item.VatPercentage,
                    ProfitPercentage = item.ProfitPercentage,
                    MinimumStockLevel = 5m
                };
                _db.Products.Add(newProd);
                await _db.SaveChangesAsync();
                productId = newProd.Id;
            }

            decimal lineBase = item.BuyingPrice * item.Quantity;
            decimal allocatedExpense = totalBaseCost > 0
                ? Math.Round(totalShared * (lineBase / totalBaseCost), 2, MidpointRounding.AwayFromZero)
                : Math.Round(totalShared / request.Items.Count, 2, MidpointRounding.AwayFromZero);

            await _inventoryService.RecordPurchaseAndPricingAsync(productId, new PriceCalculationRequest
            {
                BuyingPrice = item.BuyingPrice,
                Quantity = item.Quantity,
                UnitsPerBulkPackage = Math.Max(1, item.UnitsPerBulkPackage),
                TransportationCost = allocatedExpense,
                VatPercentage = item.VatPercentage,
                ProfitPercentage = item.ProfitPercentage
            }, updateProductSellingPrice: true, notes: request.Notes ?? "Bulk city purchase");

            savedCount++;
        }

        return Json(new { success = true, savedCount });
    }
}
