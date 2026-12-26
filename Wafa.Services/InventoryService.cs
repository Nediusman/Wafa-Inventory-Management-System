using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Core.Enums;
using Wafa.Core.Events;
using Wafa.Core.Models;
using Wafa.Data;

namespace Wafa.Services;

public interface IInventoryService
{
    Task<Product> AdjustStockAsync(int productId, decimal quantityDelta, StockMovementType movementType, string? reference = null, string? notes = null);
    Task<PurchaseCostEntry> RecordPurchaseAndPricingAsync(int productId, PriceCalculationRequest request, bool updateProductSellingPrice, string? notes = null);
    Task CheckLowStockAsync();
}

public class InventoryService : IInventoryService
{
    private readonly WafaDbContext _db;
    private readonly IPricingService _pricingService;
    private readonly IEventBus _eventBus;

    public InventoryService(WafaDbContext db, IPricingService pricingService, IEventBus eventBus)
    {
        _db = db;
        _pricingService = pricingService;
        _eventBus = eventBus;
    }

    public async Task<Product> AdjustStockAsync(int productId, decimal quantityDelta, StockMovementType movementType, string? reference = null, string? notes = null)
    {
        var product = await _db.Products.FindAsync(productId)
            ?? throw new KeyNotFoundException($"Product {productId} not found.");

        decimal previousStock = product.CurrentStock;
        decimal newStock = previousStock + quantityDelta;
        if (newStock < 0)
        {
            throw new InvalidOperationException($"Insufficient stock for '{product.Name}'. Available: {previousStock}, requested change: {quantityDelta}.");
        }

        product.CurrentStock = newStock;
        product.UpdatedAt = DateTime.UtcNow;

        _db.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            MovementType = movementType,
            QuantityChange = quantityDelta,
            StockAfter = newStock,
            Reference = reference,
            Notes = notes,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        _eventBus.Publish(this, new StockChangedEventArgs
        {
            ProductId = product.Id,
            ProductName = product.Name,
            PreviousStock = previousStock,
            NewStock = newStock,
            MinimumStockLevel = product.MinimumStockLevel,
            Reason = movementType.ToString()
        });

        if (newStock <= 0)
        {
            _eventBus.Publish(this, new OutOfStockEventArgs
            {
                ProductId = product.Id,
                ProductName = product.Name
            });
        }
        else if (newStock <= product.MinimumStockLevel)
        {
            _eventBus.Publish(this, new LowStockDetectedEventArgs
            {
                ProductId = product.Id,
                ProductName = product.Name,
                CurrentStock = newStock,
                MinimumStockLevel = product.MinimumStockLevel
            });
        }

        return product;
    }

    public async Task<PurchaseCostEntry> RecordPurchaseAndPricingAsync(int productId, PriceCalculationRequest request, bool updateProductSellingPrice, string? notes = null)
    {
        var product = await _db.Products.FindAsync(productId)
            ?? throw new KeyNotFoundException($"Product {productId} not found.");

        var calc = _pricingService.Calculate(request);
        int unitsPerBulk = request.UnitsPerBulkPackage <= 0 ? 1 : request.UnitsPerBulkPackage;

        var entry = new PurchaseCostEntry
        {
            ProductId = productId,
            PurchaseDate = DateTime.UtcNow,
            Quantity = request.Quantity,
            UnitsPerBulkPackage = unitsPerBulk,
            UnitBuyingPrice = request.BuyingPrice,
            TransportationCost = request.TransportationCost,
            LoadingUnloadingCost = request.LoadingUnloadingCost,
            PackagingCost = request.PackagingCost,
            CustomsCost = request.CustomsCost,
            StorageCost = request.StorageCost,
            LaborCost = request.LaborCost,
            OtherExpenses = request.OtherExpenses,
            VatPercentage = request.VatPercentage,
            ProfitPercentage = request.ProfitPercentage,
            TotalCost = calc.TotalProductCost,
            CostPerUnit = calc.CostPerUnit,
            RecommendedSellingPrice = calc.RecommendedSellingPrice,
            Notes = notes
        };

        _db.PurchaseCostEntries.Add(entry);

        product.BuyingPrice = request.BuyingPrice;
        product.UnitsPerBulkPackage = unitsPerBulk;
        product.CostPerUnit = calc.CostPerUnit;
        product.RecommendedSellingPrice = calc.RecommendedSellingPrice;
        product.VatPercentage = request.VatPercentage;
        product.ProfitPercentage = request.ProfitPercentage;
        if (updateProductSellingPrice)
        {
            product.SellingPrice = calc.FinalSellingPrice;
        }
        product.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        decimal addedSellableUnits = request.Quantity * unitsPerBulk;
        if (addedSellableUnits > 0)
        {
            await AdjustStockAsync(productId, addedSellableUnits, StockMovementType.Purchase, $"PO-{entry.Id}", notes ?? $"Stock purchase ({request.Quantity:0.##} x {unitsPerBulk})");
        }

        return entry;
    }

    public async Task CheckLowStockAsync()
    {
        var lowProducts = await _db.Products
            .Where(p => p.IsActive && p.CurrentStock <= p.MinimumStockLevel)
            .ToListAsync();

        foreach (var p in lowProducts)
        {
            if (p.CurrentStock <= 0)
            {
                _eventBus.Publish(this, new OutOfStockEventArgs
                {
                    ProductId = p.Id,
                    ProductName = p.Name
                });
            }
            else
            {
                _eventBus.Publish(this, new LowStockDetectedEventArgs
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    CurrentStock = p.CurrentStock,
                    MinimumStockLevel = p.MinimumStockLevel
                });
            }
        }
    }
}
