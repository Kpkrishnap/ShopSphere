using ShopSphere.Domain.Enums;
using ShopSphere.Domain.ValueObjects;

namespace ShopSphere.Domain.Strategies;

/// <summary>
/// Abstract base class implementing the Strategy &amp; Template Method patterns
/// for discount and coupon pricing calculations.
/// Demonstrates Abstraction, Inheritance, Encapsulation, and Runtime Polymorphism.
/// </summary>
public abstract class PricingStrategy
{
    public abstract DiscountType DiscountType { get; }
    public abstract string StrategyName { get; }

    /// <summary>
    /// Template method enforcing non-negative bounds and optional maximum discount caps.
    /// </summary>
    public Money CalculateDiscount(Money baseAmount, decimal? maxCap = null)
    {
        if (baseAmount.Amount <= 0m)
            return Money.Zero(baseAmount.Currency);

        var rawDiscount = ComputeRawDiscount(baseAmount);

        if (maxCap.HasValue && rawDiscount.Amount > maxCap.Value)
            rawDiscount = new Money(maxCap.Value, baseAmount.Currency);

        if (rawDiscount.Amount > baseAmount.Amount)
            rawDiscount = baseAmount;

        return rawDiscount.EnsureNonNegative();
    }

    public Money ApplyDiscount(Money baseAmount, decimal? maxCap = null)
        => (baseAmount - CalculateDiscount(baseAmount, maxCap)).EnsureNonNegative();

    /// <summary>
    /// Subclasses provide the concrete discount calculation formula.
    /// </summary>
    protected abstract Money ComputeRawDiscount(Money baseAmount);
}

public sealed class PercentagePricingStrategy(decimal percentage) : PricingStrategy
{
    public decimal Percentage { get; } = Math.Clamp(percentage, 0m, 100m);

    public override DiscountType DiscountType => DiscountType.Percentage;
    public override string StrategyName => $"{Percentage:0.##}% Off";

    protected override Money ComputeRawDiscount(Money baseAmount)
        => baseAmount * (Percentage / 100m);
}

public sealed class FixedAmountPricingStrategy(decimal flatAmount) : PricingStrategy
{
    public decimal FlatAmount { get; } = Math.Max(0m, flatAmount);

    public override DiscountType DiscountType => DiscountType.FixedAmount;
    public override string StrategyName => $"Flat {FlatAmount:N2} Off";

    protected override Money ComputeRawDiscount(Money baseAmount)
        => new(FlatAmount, baseAmount.Currency);
}

/// <summary>
/// Tiered enterprise bulk discount strategy (polymorphic extension with zero modification to existing code — OCP).
/// </summary>
public sealed class TieredBulkPricingStrategy(int quantity) : PricingStrategy
{
    public int Quantity { get; } = Math.Max(1, quantity);

    public override DiscountType DiscountType => DiscountType.Percentage;
    public override string StrategyName => $"Bulk Tier ({Quantity} units)";

    protected override Money ComputeRawDiscount(Money baseAmount)
    {
        var tierPercent = Quantity switch
        {
            >= 20 => 12m,
            >= 10 => 8m,
            >= 5 => 4m,
            _ => 0m
        };

        return baseAmount * (tierPercent / 100m);
    }
}

/// <summary>
/// Factory class encapsulating strategy instantiation based on domain enum.
/// </summary>
public static class PricingStrategyFactory
{
    public static PricingStrategy Create(DiscountType discountType, decimal value)
        => discountType switch
        {
            DiscountType.Percentage => new PercentagePricingStrategy(value),
            DiscountType.FixedAmount => new FixedAmountPricingStrategy(value),
            _ => throw new ArgumentOutOfRangeException(nameof(discountType), discountType, "Unsupported discount type.")
        };
}

