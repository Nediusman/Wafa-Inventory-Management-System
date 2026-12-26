using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Core.Enums;
using Wafa.Core.Events;
using Wafa.Data;
using Wafa.Services;
using Xunit;

namespace Wafa.Tests;

public class EventDrivenServicesTests
{
    private static WafaDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<WafaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new WafaDbContext(options);
    }

    [Fact]
    public async Task AdjustStock_RaisesStockChanged_LowStock_AndOutOfStock_Events()
    {
        await using var db = CreateInMemoryDb();
        var bus = new InMemoryEventBus();
        var inventory = new InventoryService(db, new PricingService(), bus);

        var cat = new Category { Name = "Test" };
        db.Categories.Add(cat);
        await db.SaveChangesAsync();

        var product = new Product
        {
            Name = "Teff 50kg",
            CategoryId = cat.Id,
            CurrentStock = 10m,
            MinimumStockLevel = 5m,
            CostPerUnit = 5000m,
            SellingPrice = 6000m
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var stockChangedCount = 0;
        var lowStockCount = 0;
        var outOfStockCount = 0;

        using var sub1 = bus.Subscribe<StockChangedEventArgs>((_, _) => stockChangedCount++);
        using var sub2 = bus.Subscribe<LowStockDetectedEventArgs>((_, _) => lowStockCount++);
        using var sub3 = bus.Subscribe<OutOfStockEventArgs>((_, _) => outOfStockCount++);

        await inventory.AdjustStockAsync(product.Id, -6m, StockMovementType.Sale); // stock = 4 (<= min 5)
        Assert.Equal(1, stockChangedCount);
        Assert.Equal(1, lowStockCount);
        Assert.Equal(0, outOfStockCount);

        await inventory.AdjustStockAsync(product.Id, -4m, StockMovementType.Sale); // stock = 0 (out of stock)
        Assert.Equal(2, stockChangedCount);
        Assert.Equal(1, outOfStockCount);
    }

    [Fact]
    public async Task CompleteSale_CreditSale_DeductsStock_RecordsDebt_AndPublishesSaleCompleted()
    {
        await using var db = CreateInMemoryDb();
        var bus = new InMemoryEventBus();
        var inventory = new InventoryService(db, new PricingService(), bus);
        var credit = new CreditService(db, bus);
        var sales = new SalesService(db, inventory, credit, bus);

        var cat = new Category { Name = "Beverages" };
        db.Categories.Add(cat);
        await db.SaveChangesAsync();

        var product = new Product
        {
            Name = "Buna 1kg",
            CategoryId = cat.Id,
            CurrentStock = 20m,
            MinimumStockLevel = 5m,
            CostPerUnit = 700m,
            SellingPrice = 1150m,
            VatPercentage = 15m
        };
        var customer = new Customer
        {
            FullName = "Abebe",
            CreditLimit = 10000m,
            CurrentBalance = 0m
        };
        db.Products.Add(product);
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        SaleCompletedEventArgs? capturedSale = null;
        using var sub = bus.Subscribe<SaleCompletedEventArgs>((_, e) => capturedSale = e);

        var sale = await sales.CompleteSaleAsync(new CreateSaleRequest
        {
            CustomerId = customer.Id,
            PaymentType = PaymentType.Credit,
            AmountPaid = 300m,
            Items = new List<SaleLineInput> { new() { ProductId = product.Id, Quantity = 2m } }
        });

        Assert.NotNull(capturedSale);
        Assert.Equal(2300m, sale.TotalAmount);
        Assert.Equal(18m, (await db.Products.FindAsync(product.Id))!.CurrentStock);
        Assert.Equal(2000m, (await db.Customers.FindAsync(customer.Id))!.CurrentBalance);

        // Partial payment
        await credit.RecordPaymentAsync(customer.Id, 500m, "Partial");
        Assert.Equal(1500m, (await db.Customers.FindAsync(customer.Id))!.CurrentBalance);

        // Full payment
        await credit.RecordPaymentAsync(customer.Id, 1500m, "Full");
        Assert.Equal(0m, (await db.Customers.FindAsync(customer.Id))!.CurrentBalance);
    }

    [Fact]
    public async Task CheckOverdueCredits_PublishesCreditOverdueEvent()
    {
        await using var db = CreateInMemoryDb();
        var bus = new InMemoryEventBus();
        var credit = new CreditService(db, bus);

        var customer = new Customer { FullName = "Overdue Cust", CurrentBalance = 1200m, CreditLimit = 5000m };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        db.CreditTransactions.Add(new CreditTransaction
        {
            CustomerId = customer.Id,
            TransactionType = CreditTransactionType.Debt,
            Amount = 1200m,
            BalanceAfter = 1200m,
            DueDate = DateTime.UtcNow.AddDays(-5),
            IsSettled = false
        });
        await db.SaveChangesAsync();

        CreditOverdueEventArgs? overdueEvent = null;
        using var sub = bus.Subscribe<CreditOverdueEventArgs>((_, e) => overdueEvent = e);

        var count = await credit.CheckOverdueCreditsAsync();
        Assert.Equal(1, count);
        Assert.NotNull(overdueEvent);
        Assert.Equal(1200m, overdueEvent!.OverdueAmount);
        Assert.True(overdueEvent.DaysOverdue >= 5);
    }
}
