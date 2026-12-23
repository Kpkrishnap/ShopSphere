using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Features.Auth;
using ShopSphere.Application.Features.Catalog;
using ShopSphere.Application.Features.Shopping;
using ShopSphere.Domain.Entities.Identity;
using ShopSphere.Domain.Enums;
using ShopSphere.Infrastructure.Identity;
using ShopSphere.Infrastructure.Options;
using ShopSphere.Infrastructure.Payments;
using ShopSphere.Infrastructure.Services;
using Xunit;

namespace ShopSphere.UnitTests.Application;

public class AuthAndSecurityTests
{
    [Fact]
    public void RegisterValidator_ShouldRejectWeakPassword()
    {
        var validator = new RegisterRequestValidator();
        var result = validator.Validate(new RegisterRequest("user@test.com", "weak", "Jane", "Doe", null));
        result.IsValid.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
    }

    [Fact]
    public void RegisterValidator_ShouldAcceptStrongPassword()
    {
        var validator = new RegisterRequestValidator();
        var result = validator.Validate(new RegisterRequest("user@test.com", "StrongPass@123", "Jane", "Doe", "+91-9800000000"));
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void JwtTokenService_ShouldGenerateValidAccessAndHashedRefreshTokens()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "ShopSphereTest",
            Audience = "ShopSphereClientTest",
            SecretKey = "SuperSecretUnitTestKey_Minimum32CharsLong!",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        });
        var service = new JwtTokenService(options, new SystemDateTimeProvider());
        var user = new User { Email = "admin@test.com", FirstName = "Test", LastName = "Admin" };

        var (accessToken, expiresAt) = service.GenerateAccessToken(user, ["Admin", "Customer"]);
        accessToken.Should().NotBeNullOrWhiteSpace();
        expiresAt.Should().BeAfter(DateTimeOffset.UtcNow);

        var rawRefresh1 = service.GenerateRefreshToken();
        var rawRefresh2 = service.GenerateRefreshToken();
        rawRefresh1.Should().NotBe(rawRefresh2);
        service.HashToken(rawRefresh1).Should().NotBe(rawRefresh1);
        service.HashToken(rawRefresh1).Should().Be(service.HashToken(rawRefresh1));
    }

    [Fact]
    public void PasswordHasher_ShouldHashAndVerifyPassword()
    {
        var hasher = new PasswordHasherService();
        var user = new User { Email = "hash@test.com" };

        var hash = hasher.HashPassword(user, "MySecure@Pass1");
        hash.Should().NotBe("MySecure@Pass1");
        hasher.VerifyPassword(user, hash, "MySecure@Pass1").Should().BeTrue();
        hasher.VerifyPassword(user, hash, "WrongPassword!").Should().BeFalse();
    }

    [Fact]
    public void MockPaymentGateway_ShouldVerifyOnlyMatchingSignature()
    {
        var gateway = new MockPaymentGateway(NullLogger<MockPaymentGateway>.Instance);
        const string orderId = "mock_order_123";
        const string paymentId = "mock_pay_456";
        var validSig = MockPaymentGateway.ComputeMockSignature(orderId, paymentId);

        gateway.VerifyPaymentSignature(new PaymentVerificationRequest(orderId, paymentId, validSig)).Should().BeTrue();
        gateway.VerifyPaymentSignature(new PaymentVerificationRequest(orderId, paymentId, "tampered_sig")).Should().BeFalse();
    }

    [Fact]
    public void CreateProductValidator_ShouldRejectNegativePrice()
    {
        var validator = new CreateProductValidator();
        var result = validator.Validate(new CreateProductRequest(
            "Test", "SKU-1", null, "Desc", -10, null, 18, null, false, true, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void AddCartItemValidator_ShouldRejectZeroQuantity()
    {
        var validator = new AddCartItemValidator();
        validator.Validate(new AddCartItemRequest(Guid.NewGuid(), null, 0)).IsValid.Should().BeFalse();
        validator.Validate(new AddCartItemRequest(Guid.NewGuid(), null, 3)).IsValid.Should().BeTrue();
    }

    [Fact]
    public void UpsertAddressValidator_ShouldValidateRequiredFields()
    {
        var validator = new UpsertAddressValidator();
        var invalid = new UpsertAddressRequest("", "", "", "", null, null, "", "", "", "", AddressType.Shipping, true, false);
        validator.Validate(invalid).IsValid.Should().BeFalse();
    }
}

