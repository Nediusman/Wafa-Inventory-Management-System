using Wafa.Core.Models;
using Wafa.Services;
using Xunit;

namespace Wafa.Tests;

public class PricingServiceTests
{
    private readonly PricingService _service = new();

    [Fact]
    public void Calculate_IncludesAllAdditionalExpenses_AndVat_AndProfit()
    {
        var request = new PriceCalculationRequest
        {
            BuyingPrice = 100m,
            Quantity = 10m,
            TransportationCost = 50m,
            LoadingUnloadingCost = 20m,
            PackagingCost = 15m,
            CustomsCost = 10m,
            StorageCost = 5m,
            LaborCost = 30m,
            OtherExpenses = 20m, // Total additional = 150m
            VatPercentage = 15m,
            ProfitPercentage = 20m
        };

        var result = _service.Calculate(request);

        Assert.Equal(1000m, result.BasePurchaseCost);
        Assert.Equal(150m, result.TotalAdditionalExpenses);
        Assert.Equal(1150m, result.TotalProductCost);
        Assert.Equal(115m, result.CostPerUnit);
        Assert.Equal(138m, result.PriceBeforeVat); // 115 * 1.20
        Assert.Equal(20.70m, result.VatAmountPerUnit); // 138 * 0.15
        Assert.Equal(158.70m, result.RecommendedSellingPrice);
        Assert.Equal(158.70m, result.FinalSellingPrice);
        Assert.Equal(23m, result.ExpectedProfitPerItem); // 138 - 115
        Assert.Equal(230m, result.TotalExpectedProfit);
    }

    [Fact]
    public void Calculate_WithManualSellingPrice_OverridesFinalPriceAndRecalculatesProfit()
    {
        var request = new PriceCalculationRequest
        {
            BuyingPrice = 200m,
            Quantity = 5m,
            TransportationCost = 50m,
            VatPercentage = 15m,
            ProfitPercentage = 20m,
            ManualSellingPrice = 345m // Net = 300, CostPerUnit = 210 => Profit = 90
        };

        var result = _service.Calculate(request);

        Assert.Equal(210m, result.CostPerUnit);
        Assert.Equal(345m, result.FinalSellingPrice);
        Assert.Equal(90m, result.ExpectedProfitPerItem);
        Assert.Equal(450m, result.TotalExpectedProfit);
    }

    [Fact]
    public void Calculate_CartonWithPacks_DividesBuyingPriceAndExpensesPerPack()
    {
        // Example: Biscuits bought in 2 Cartons, 24 Packs per Carton = 48 Packs total
        var request = new PriceCalculationRequest
        {
            BuyingPrice = 1200m,          // 1,200 ETB per carton
            Quantity = 2m,                // 2 cartons
            UnitsPerBulkPackage = 24,     // 24 packs inside 1 carton
            TransportationCost = 96m,     // 96 ETB total expenses => 2 ETB/pack
            VatPercentage = 0m,
            ProfitPercentage = 25m        // 25% profit on 52 ETB => 65 ETB/pack
        };

        var result = _service.Calculate(request);

        Assert.Equal(48m, result.TotalSellableUnits);
        Assert.Equal(50m, result.BuyingPricePerSellableUnit);
        Assert.Equal(2m, result.ExpensesPerSellableUnit);
        Assert.Equal(52m, result.CostPerUnit);
        Assert.Equal(65m, result.RecommendedSellingPrice);
        Assert.Equal(13m, result.ExpectedProfitPerItem);          // 13 ETB profit per pack
        Assert.Equal(312m, result.ExpectedProfitPerBulkPackage);  // 13 * 24 = 312 ETB profit per carton
        Assert.Equal(624m, result.TotalExpectedProfit);           // 13 * 48 = 624 ETB total profit
    }
}
