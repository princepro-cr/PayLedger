namespace PayLedger.Domain.Common;

/// <summary>Business limits in one place, so they are easy to find and test.</summary>
public static class TransactionLimits
{
    public const long MinAmountCents = 1;            // R0.01
    public const long MaxAmountCents = 5_000_000;    // R50,000.00
    public const int MaxReferenceLength = 140;
}