using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Domain.Enums;
using ShopSphere.Domain.Exceptions;
using ShopSphere.Domain.Strategies;
using ShopSphere.Domain.ValueObjects;
using ShopSphere.Infrastructure.Payments;
using Xunit;

namespace ShopSphere.UnitTests.Domain;

public class OopAndEnterpriseTests
{
    [Fact]
    public void MoneyValueObject_ShouldSupportImmutableArithmeticAndGuardCurrencyMismatch()
    {
        var price = Money.Inr(1000.555m);
        price.Amount.Should().Be(1000.56m);

        var total = price + Money.Inr(99.44m);
        total.Amount.Should().Be(1100.00m);
        price.Amount.Should().Be(1000.56m); // Immutable

        var usd = new Money(10m, "USD");
        var act = () => _ = price + usd;
        act.Should().Throw<DomainException>().WithMessage("*mismatched currencies*");
    }

    [Fact]
    public void PricingStrategies_ShouldDemonstrateRuntimePolymorphismAndCaps()
    {
        var basePrice = Money.Inr(10_000m);

        PricingStrategy percentage = PricingStrategyFactory.Create(DiscountType.Percentage, 20m);
        percentage.CalculateDiscount(basePrice, maxCap: 1_500m).Amount.Should().Be(1_500m);
        percentage.ApplyDiscount(basePrice, maxCap: 1_500m).Amount.Should().Be(8_500m);

        PricingStrategy fixedFlat = PricingStrategyFactory.Create(DiscountType.FixedAmount, 25_000m);
        fixedFlat.CalculateDiscount(basePrice).Amount.Should().Be(10_000m); // Clamped to base price
        fixedFlat.ApplyDiscount(basePrice).Amount.Should().Be(0m);

        PricingStrategy bulk = new TieredBulkPricingStrategy(quantity: 20);
        bulk.CalculateDiscount(basePrice).Amount.Should().Be(1_200m); // 12% bulk tier
    }

    [Fact]
    public async Task PaymentGatewayBase_ShouldValidateAmountAndResolveViaFactory()
    {
        var mock = new MockPaymentGateway(NullLogger<MockPaymentGateway>.Instance);
        var factory = new PaymentGatewayFactory([mock]);
        var resolved = factory.Resolve(PaymentProvider.Mock);

        resolved.Should().BeAssignableTo<PaymentGatewayBase>();
        resolved.Provider.Should().Be(PaymentProvider.Mock);

        var invalidReq = new PaymentOrderRequest(Guid.NewGuid(), "SS-1", 0m, "INR", "a@b.com", "Test");
        var act = async () => await resolved.CreatePaymentOrderAsync(invalidReq);
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();

        var validResult = await resolved.CreatePaymentOrderAsync(
            new PaymentOrderRequest(Guid.NewGuid(), "SS-100", 499m, "INR", "a@b.com", "Test"));
        validResult.GatewayOrderId.Should().StartWith("mock_order_");
    }
}

