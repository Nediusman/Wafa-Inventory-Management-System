using System.ComponentModel.DataAnnotations;
using Wafa.Core.Enums;

namespace Wafa.Core.Entities;

public class User
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Username { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? Email { get; set; }

    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    public string PasswordSalt { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Cashier;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Description { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(60)]
    public string? Sku { get; set; }

    [MaxLength(80)]
    public string? Barcode { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public BuyingUnit BuyingUnit { get; set; } = BuyingUnit.Piece;
    public int UnitsPerBulkPackage { get; set; } = 1;

    [MaxLength(40)]
    public string SellingUnitName { get; set; } = "Piece";

    public decimal BuyingPrice { get; set; }
    public decimal CostPerUnit { get; set; }
    public decimal RecommendedSellingPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal VatPercentage { get; set; } = 15m;
    public decimal ProfitPercentage { get; set; } = 20m;

    public decimal CurrentStock { get; set; }
    public decimal MinimumStockLevel { get; set; } = 5m;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PurchaseCostEntry> PurchaseCostEntries { get; set; } = new List<PurchaseCostEntry>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}

public class PurchaseCostEntry
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;
    public decimal Quantity { get; set; }
    public int UnitsPerBulkPackage { get; set; } = 1;
    public decimal UnitBuyingPrice { get; set; }

    public decimal TransportationCost { get; set; }
    public decimal LoadingUnloadingCost { get; set; }
    public decimal PackagingCost { get; set; }
    public decimal CustomsCost { get; set; }
    public decimal StorageCost { get; set; }
    public decimal LaborCost { get; set; }
    public decimal OtherExpenses { get; set; }

    public decimal VatPercentage { get; set; }
    public decimal ProfitPercentage { get; set; }

    public decimal TotalCost { get; set; }
    public decimal CostPerUnit { get; set; }
    public decimal RecommendedSellingPrice { get; set; }

    [MaxLength(300)]
    public string? Notes { get; set; }
}

public class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public StockMovementType MovementType { get; set; }
    public decimal QuantityChange { get; set; }
    public decimal StockAfter { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(250)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? Phone { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    public decimal CreditLimit { get; set; } = 10000m;
    public decimal CurrentBalance { get; set; }
    public int DefaultDueDays { get; set; } = 14;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CreditTransaction> CreditTransactions { get; set; } = new List<CreditTransaction>();
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
}

public class Sale
{
    public int Id { get; set; }

    [Required, MaxLength(40)]
    public string ReceiptNumber { get; set; } = string.Empty;

    public DateTime SaleDate { get; set; } = DateTime.UtcNow;

    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int? UserId { get; set; }
    public PaymentType PaymentType { get; set; } = PaymentType.Cash;

    public decimal Subtotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalCost { get; set; }
    public decimal EstimatedProfit { get; set; }
    public decimal AmountPaid { get; set; }
    public DateTime? DueDate { get; set; }

    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
}

public class SaleItem
{
    public int Id { get; set; }
    public int SaleId { get; set; }
    public Sale? Sale { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }
    public decimal LineProfit { get; set; }
}

public class CreditTransaction
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int? SaleId { get; set; }
    public CreditTransactionType TransactionType { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public DateTime? DueDate { get; set; }
    public bool IsSettled { get; set; }

    [MaxLength(250)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Expense
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Category { get; set; } = "Operational";

    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;

    [MaxLength(250)]
    public string? Notes { get; set; }
}

public class Setting
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Key { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Value { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }
}

public class SyncQueueItem
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string EntityType { get; set; } = string.Empty;

    [MaxLength(80)]
    public string EntityId { get; set; } = string.Empty;

    [Required]
    public string PayloadJson { get; set; } = string.Empty;

    public bool IsSynced { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SyncedAt { get; set; }
}
