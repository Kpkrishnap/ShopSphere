using ShopSphere.Domain.Common;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Domain.Entities.Customers;

public class CustomerProfile : AuditableEntity
{
    public Guid UserId { get; set; }
    public Identity.User User { get; set; } = null!;

    public DateOnly? DateOfBirth { get; set; }
    public Gender Gender { get; set; } = Gender.Unspecified;
    public string? AvatarUrl { get; set; }
    public string? PreferredLanguage { get; set; } = "en";
    public string? PreferredCurrency { get; set; } = "INR";
    public bool MarketingOptIn { get; set; }
    public int LoyaltyPoints { get; set; }
}

public class Address : FullAuditableEntity
{
    public Guid UserId { get; set; }
    public Identity.User User { get; set; } = null!;

    public string Label { get; set; } = "Home";
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string? Landmark { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = "India";
    public AddressType AddressType { get; set; } = AddressType.Shipping;
    public bool IsDefaultShipping { get; set; }
    public bool IsDefaultBilling { get; set; }
}

