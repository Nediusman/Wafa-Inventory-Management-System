using Wafa.Core.Models;

namespace Wafa.Services;

public interface IPricingService
{
    PriceCalculationResult Calculate(PriceCalculationRequest request);
}

public class PricingService : IPricingService
{
    public PriceCalculationResult Calculate(PriceCalculationRequest request)
    {
        decimal qty = request.Quantity <= 0 ? 1m : request.Quantity;
        decimal basePurchaseCost = Math.Round(request.BuyingPrice * qty, 2, MidpointRounding.AwayFromZero);

        decimal additionalExpenses =
            request.TransportationCost +
            request.LoadingUnloadingCost +
            request.PackagingCost +
            request.CustomsCost +
            request.StorageCost +
            request.LaborCost +
            request.OtherExpenses;

        decimal totalProductCost = Math.Round(basePurchaseCost + additionalExpenses, 2, MidpointRounding.AwayFromZero);
        decimal costPerUnit = Math.Round(totalProductCost / qty, 2, MidpointRounding.AwayFromZero);

        decimal priceBeforeVat = Math.Round(costPerUnit * (1m + request.ProfitPercentage / 100m), 2, MidpointRounding.AwayFromZero);
        decimal vatAmountPerUnit = Math.Round(priceBeforeVat * (request.VatPercentage / 100m), 2, MidpointRounding.AwayFromZero);
        decimal recommendedSellingPrice = Math.Round(priceBeforeVat + vatAmountPerUnit, 2, MidpointRounding.AwayFromZero);

        decimal finalSellingPrice = request.ManualSellingPrice.HasValue && request.ManualSellingPrice.Value > 0
            ? Math.Round(request.ManualSellingPrice.Value, 2, MidpointRounding.AwayFromZero)
            : recommendedSellingPrice;

        decimal netRevenuePerUnit = request.VatPercentage > 0
            ? Math.Round(finalSellingPrice / (1m + request.VatPercentage / 100m), 2, MidpointRounding.AwayFromZero)
            : finalSellingPrice;

        decimal expectedProfitPerItem = Math.Round(netRevenuePerUnit - costPerUnit, 2, MidpointRounding.AwayFromZero);
        decimal totalExpectedProfit = Math.Round(expectedProfitPerItem * qty, 2, MidpointRounding.AwayFromZero);
        decimal effectiveMargin = costPerUnit > 0
            ? Math.Round((expectedProfitPerItem / costPerUnit) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new PriceCalculationResult
        {
            BasePurchaseCost = basePurchaseCost,
            TotalAdditionalExpenses = Math.Round(additionalExpenses, 2, MidpointRounding.AwayFromZero),
            TotalProductCost = totalProductCost,
            CostPerUnit = costPerUnit,
            PriceBeforeVat = priceBeforeVat,
            VatAmountPerUnit = vatAmountPerUnit,
            RecommendedSellingPrice = recommendedSellingPrice,
            FinalSellingPrice = finalSellingPrice,
            ExpectedProfitPerItem = expectedProfitPerItem,
            TotalExpectedProfit = totalExpectedProfit,
            EffectiveProfitMarginPercent = effectiveMargin
        };
    }
}
