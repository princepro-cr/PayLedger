using PayLedger.Domain.Common;
using PayLedger.Domain.Enums;
using PayLedger.Domain.Exceptions;
using PayLedger.Domain.ValueObjects;

namespace PayLedger.Domain.Entities;

public class Wallet : Entity
{
    public Guid OwnerId { get; private set; }
    public string Currency { get; private set; } = "ZAR";
    public long BalanceCents { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    // Concurrency token: SQL Server changes it on every update, so two
    // requests can't overwrite each other's balance (wired up in Phase 2).
    public byte[] RowVersion { get; private set; } = [];

    public Money Balance => Money.FromCents(BalanceCents, Currency);

    private Wallet() { } // needed by EF Core

    public static Wallet Open(Guid ownerId, string currency = "ZAR")
    {
        if (ownerId == Guid.Empty)
            throw new DomainException("A wallet needs an owner.");

        return new Wallet
        {
            OwnerId = ownerId,
            Currency = Money.Zero(currency).Currency, // reuses Money's currency check
            BalanceCents = 0,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public LedgerEntry TopUp(Money amount)
    {
        EnsureValidAmount(amount);
        BalanceCents = Balance.Add(amount).Cents;
        return LedgerEntry.Create(Id, LedgerEntryType.TopUp, amount.Cents, BalanceCents, null, "Top-up");
    }

    public LedgerEntry Debit(Money amount, Guid transferId, string description)
    {
        EnsureValidAmount(amount);
        if (amount.IsGreaterThan(Balance))
            throw new InsufficientFundsException($"Wallet balance {Balance} is less than {amount}.");

        BalanceCents = Balance.Subtract(amount).Cents;
        return LedgerEntry.Create(Id, LedgerEntryType.TransferOut, -amount.Cents, BalanceCents, transferId, description);
    }

    public LedgerEntry Credit(Money amount, Guid transferId, string description)
    {
        EnsureValidAmount(amount);
        BalanceCents = Balance.Add(amount).Cents;
        return LedgerEntry.Create(Id, LedgerEntryType.TransferIn, amount.Cents, BalanceCents, transferId, description);
    }

    private void EnsureValidAmount(Money amount)
    {
        if (amount.Currency != Currency)
            throw new DomainException($"This wallet holds {Currency}, not {amount.Currency}.");
        if (amount.Cents < TransactionLimits.MinAmountCents)
            throw new DomainException("Amount must be more than zero.");
        if (amount.Cents > TransactionLimits.MaxAmountCents)
            throw new DomainException("Amount is above the R50,000 limit.");
    }
}