using ShopSphere.Domain.Exceptions;

namespace ShopSphere.Domain.ValueObjects;

/// <summary>
/// Immutable Value Object encapsulating monetary amounts and currency invariants.
/// Demonstrates Encapsulation, Immutability, Operator Overloading, and Value Equality.
/// </summary>
public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency = "INR")
    {
        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainException("Currency code is required.", "INVALID_CURRENCY");

        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency.Trim().ToUpperInvariant();
    }

    public static Money Zero(string currency = "INR") => new(0m, currency);
    public static Money Inr(decimal amount) => new(amount, "INR");

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount - other.Amount, Currency);
    }

    public Money Multiply(decimal factor) => new(Amount * factor, Currency);

    public Money EnsureNonNegative()
        => Amount < 0m ? Zero(Currency) : this;

    public static Money operator +(Money left, Money right) => left.Add(right);
    public static Money operator -(Money left, Money right) => left.Subtract(right);
    public static Money operator *(Money left, decimal factor) => left.Multiply(factor);

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"Cannot operate on mismatched currencies '{Currency}' and '{other.Currency}'.",
                "CURRENCY_MISMATCH");
        }
    }

    public override string ToString() => $"{Currency} {Amount:N2}";
}

