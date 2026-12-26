using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Core.Enums;
using Wafa.Core.Events;
using Wafa.Data;

namespace Wafa.Services;

public class SaleLineInput
{
    public int ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? OverrideUnitPrice { get; set; }
}

public class CreateSaleRequest
{
    public int? CustomerId { get; set; }
    public int? UserId { get; set; }
    public PaymentType PaymentType { get; set; } = PaymentType.Cash;
    public decimal AmountPaid { get; set; }
    public DateTime? DueDate { get; set; }
    public List<SaleLineInput> Items { get; set; } = new();
}

public interface ISalesService
{
    Task<Sale> CompleteSaleAsync(CreateSaleRequest request);
}

public class SalesService : ISalesService
{
    private readonly WafaDbContext _db;
    private readonly IInventoryService _inventoryService;
    private readonly ICreditService _creditService;
    private readonly IEventBus _eventBus;

    public SalesService(
        WafaDbContext db,
        IInventoryService inventoryService,
        ICreditService creditService,
        IEventBus eventBus)
    {
        _db = db;
        _inventoryService = inventoryService;
        _creditService = creditService;
        _eventBus = eventBus;
    }

    public async Task<Sale> CompleteSaleAsync(CreateSaleRequest request)
    {
        if (request.Items == null || request.Items.Count == 0)
            throw new InvalidOperationException("At least one item is required to complete a sale.");

        if (request.PaymentType == PaymentType.Credit && !request.CustomerId.HasValue)
            throw new InvalidOperationException("A customer must be selected for credit sales.");

        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        decimal subtotal = 0m;
        decimal vatAmount = 0m;
        decimal totalCost = 0m;
        decimal totalAmount = 0m;

        var saleItems = new List<SaleItem>();

        foreach (var line in request.Items)
        {
            if (line.Quantity <= 0)
                throw new InvalidOperationException("Sale quantity must be greater than zero.");

            if (!products.TryGetValue(line.ProductId, out var product))
                throw new KeyNotFoundException($"Product {line.ProductId} not found.");

            if (product.CurrentStock < line.Quantity)
                throw new InvalidOperationException($"Insufficient stock for '{product.Name}'. Available: {product.CurrentStock:0.##}.");

            decimal unitPrice = line.OverrideUnitPrice.HasValue && line.OverrideUnitPrice.Value > 0
                ? line.OverrideUnitPrice.Value
                : product.SellingPrice;

            decimal lineTotal = Math.Round(unitPrice * line.Quantity, 2, MidpointRounding.AwayFromZero);
            decimal netUnitPrice = product.VatPercentage > 0
                ? unitPrice / (1m + product.VatPercentage / 100m)
                : unitPrice;
            decimal lineSubtotal = Math.Round(netUnitPrice * line.Quantity, 2, MidpointRounding.AwayFromZero);
            decimal lineVat = lineTotal - lineSubtotal;
            decimal lineCost = Math.Round(product.CostPerUnit * line.Quantity, 2, MidpointRounding.AwayFromZero);
            decimal lineProfit = Math.Round(lineSubtotal - lineCost, 2, MidpointRounding.AwayFromZero);

            subtotal += lineSubtotal;
            vatAmount += lineVat;
            totalAmount += lineTotal;
            totalCost += lineCost;

            saleItems.Add(new SaleItem
            {
                ProductId = product.Id,
                Quantity = line.Quantity,
                UnitPrice = unitPrice,
                UnitCost = product.CostPerUnit,
                LineTotal = lineTotal,
                LineProfit = lineProfit
            });
        }

        decimal estimatedProfit = Math.Round(subtotal - totalCost, 2, MidpointRounding.AwayFromZero);
        decimal amountPaid = request.PaymentType == PaymentType.Cash
            ? totalAmount
            : Math.Clamp(request.AmountPaid, 0m, totalAmount);

        var sale = new Sale
        {
            ReceiptNumber = $"WF-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}",
            SaleDate = DateTime.UtcNow,
            CustomerId = request.CustomerId,
            UserId = request.UserId,
            PaymentType = request.PaymentType,
            Subtotal = subtotal,
            VatAmount = vatAmount,
            TotalAmount = totalAmount,
            TotalCost = totalCost,
            EstimatedProfit = estimatedProfit,
            AmountPaid = amountPaid,
            DueDate = request.PaymentType == PaymentType.Credit ? (request.DueDate ?? DateTime.UtcNow.AddDays(14)) : null,
            Items = saleItems
        };

        _db.Sales.Add(sale);
        await _db.SaveChangesAsync();

        // Deduct stock and emit StockChanged / LowStockDetected / OutOfStock
        foreach (var item in saleItems)
        {
            await _inventoryService.AdjustStockAsync(
                item.ProductId,
                -item.Quantity,
                StockMovementType.Sale,
                sale.ReceiptNumber,
                $"Sale {sale.ReceiptNumber}");
        }

        // Record customer debt if credit sale has remaining balance
        if (request.PaymentType == PaymentType.Credit && request.CustomerId.HasValue)
        {
            decimal debtAmount = totalAmount - amountPaid;
            if (debtAmount > 0)
            {
                await _creditService.RecordDebtAsync(
                    request.CustomerId.Value,
                    debtAmount,
                    sale.Id,
                    sale.DueDate,
                    $"Credit sale {sale.ReceiptNumber}");
            }
        }

        _eventBus.Publish(this, new SaleCompletedEventArgs
        {
            SaleId = sale.Id,
            ReceiptNumber = sale.ReceiptNumber,
            TotalAmount = sale.TotalAmount,
            EstimatedProfit = sale.EstimatedProfit,
            IsCredit = sale.PaymentType == PaymentType.Credit,
            CustomerId = sale.CustomerId
        });

        return sale;
    }
}
