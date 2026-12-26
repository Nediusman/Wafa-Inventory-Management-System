namespace Wafa.Core.Models;

public class PriceCalculationRequest
{
    public decimal BuyingPrice { get; set; }
    public decimal Quantity { get; set; } = 1m;
    public int UnitsPerBulkPackage { get; set; } = 1;
    public decimal TransportationCost { get; set; }
    public decimal LoadingUnloadingCost { get; set; }
    public decimal PackagingCost { get; set; }
    public decimal CustomsCost { get; set; }
    public decimal StorageCost { get; set; }
    public decimal LaborCost { get; set; }
    public decimal OtherExpenses { get; set; }
    public decimal VatPercentage { get; set; } = 15m;
    public decimal ProfitPercentage { get; set; } = 20m;
    public decimal? ManualSellingPrice { get; set; }
}

public class PriceCalculationResult
{
    public decimal TotalSellableUnits { get; set; }
    public decimal BuyingPricePerSellableUnit { get; set; }
    public decimal ExpensesPerSellableUnit { get; set; }
    public decimal BasePurchaseCost { get; set; }
    public decimal TotalAdditionalExpenses { get; set; }
    public decimal TotalProductCost { get; set; }
    public decimal CostPerUnit { get; set; }
    public decimal PriceBeforeVat { get; set; }
    public decimal VatAmountPerUnit { get; set; }
    public decimal RecommendedSellingPrice { get; set; }
    public decimal FinalSellingPrice { get; set; }
    public decimal ExpectedProfitPerItem { get; set; }
    public decimal ExpectedProfitPerBulkPackage { get; set; }
    public decimal TotalExpectedProfit { get; set; }
    public decimal EffectiveProfitMarginPercent { get; set; }
}

public class ProductSalesSummary
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal QuantitySold { get; set; }
    public decimal Revenue { get; set; }
    public decimal Profit { get; set; }
    public decimal CurrentStock { get; set; }
}

public class OverdueCustomerAlert
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public decimal CurrentBalance { get; set; }
    public DateTime EarliestDueDate { get; set; }
    public int DaysOverdue { get; set; }
}

public class LowStockAlert
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal CurrentStock { get; set; }
    public decimal MinimumStockLevel { get; set; }
    public bool IsOutOfStock => CurrentStock <= 0;
}

public class DailyTrendPoint
{
    public string DateLabel { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public decimal Profit { get; set; }
}

public class CategoryValuePoint
{
    public string CategoryName { get; set; } = string.Empty;
    public decimal InventoryValue { get; set; }
    public int ProductCount { get; set; }
}

public class DashboardInsightsDto
{
    public decimal TodayRevenue { get; set; }
    public decimal TodayEstimatedProfit { get; set; }
    public int TodaySalesCount { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public decimal MonthlyEstimatedProfit { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public decimal TotalCustomerCredit { get; set; }
    public decimal RecommendedDailyEqubSaving { get; set; }
    public decimal EqubSavingPercent { get; set; } = 15m;
    public List<DailyTrendPoint> Last7DaysTrend { get; set; } = new();
    public List<CategoryValuePoint> CategoryBreakdown { get; set; } = new();
    public List<ProductSalesSummary> TopSellingProducts { get; set; } = new();
    public List<ProductSalesSummary> SlowMovingProducts { get; set; } = new();
    public List<LowStockAlert> LowStockAlerts { get; set; } = new();
    public List<OverdueCustomerAlert> OverdueCredits { get; set; } = new();
    public IReadOnlyList<string> RecentEvents { get; set; } = Array.Empty<string>();
}

public class SalesReportDto
{
    public string PeriodLabel { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalTransactions { get; set; }
    public decimal CashSalesTotal { get; set; }
    public decimal CreditSalesTotal { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalCost { get; set; }
    public decimal EstimatedProfit { get; set; }
    public decimal RecommendedEqubContribution { get; set; }
    public List<ProductSalesSummary> ProductBreakdown { get; set; } = new();
}
