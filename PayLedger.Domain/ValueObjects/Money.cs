using System.Globalization;
using PayLedger.Domain.Exceptions;

namespace PayLedger.Domain.ValueObjects;

/// <summary>
/// An amount of money stored as whole cents (R150.25 = 15025).
/// Immutable: every operation returns a new Money.
/// </summary>
public sealed record Money
{
    public long Cents { get; }
    public string Currency { get; }

    // Private: the only way in is FromCents / FromRands,
    // so an invalid Money can never exist.
    private Money(long cents, string currency)
    {
        Cents = cents;
        Currency = currency;
    }

    public static Money FromCents(long cents, string currency = "ZAR")
    {
        if (cents < 0)
            throw new DomainException("Money cannot be negative.");

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new DomainException("Currency must be a 3-letter code, for example ZAR.");

        return new Money(cents, currency.Trim().ToUpperInvariant());
    }

    public static Money FromRands(decimal rands, string currency = "ZAR")
    {
        if (decimal.Round(rands, 2) != rands)
            throw new DomainException("An amount can have at most 2 decimal places.");

        return FromCents((long)(rands * 100), currency);
    }

    public static Money Zero(string currency = "ZAR") => FromCents(0, currency);

    public bool IsZero => Cents == 0;

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(checked(Cents + other.Cents), Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        if (other.Cents > Cents)
            throw new DomainException("The result cannot be negative.");

        return new Money(Cents - other.Cents, Currency);
    }

    public bool IsGreaterThan(Money other)
    {
        EnsureSameCurrency(other);
        return Cents > other.Cents;
    }

    private void EnsureSameCurrency(Money other)
    {
        if (other.Currency != Currency)
            throw new DomainException($"Cannot mix {Currency} and {other.Currency}.");
    }

    // 15025 ZAR -> "ZAR 150.25", the same on every PC whatever its language settings
    public override string ToString() =>
        $"{Currency} {(Cents / 100m).ToString("0.00", CultureInfo.InvariantCulture)}";
}