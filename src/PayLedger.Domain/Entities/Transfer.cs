using PayLedger.Domain.Common;
using PayLedger.Domain.Exceptions;
using PayLedger.Domain.ValueObjects;

namespace PayLedger.Domain.Entities;

/// <summary>
/// Money moving between two wallets. Execute() does the whole double-entry
/// move: one debit, one credit, and the Transfer record.
/// </summary>
public class Transfer : Entity
{
    public Guid FromWalletId { get; private set; }
    public Guid ToWalletId { get; private set; }
    public long AmountCents { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public Guid InitiatedByUserId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    private Transfer() { } // needed by EF Core

    public static TransferResult Execute(Wallet from, Wallet to, Money amount,
        Guid initiatedByUserId, string idempotencyKey, string? reference)
    {
        if (from.Id == to.Id)
            throw new DomainException("You cannot transfer to the same wallet.");
        if (from.Currency != to.Currency)
            throw new DomainException("Both wallets must use the same currency.");
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 64)
            throw new DomainException("An idempotency key of up to 64 characters is required.");

        var cleanReference = (reference ?? string.Empty).Trim();
        if (cleanReference.Length > TransactionLimits.MaxReferenceLength)
            throw new DomainException("Reference is too long.");

        var transfer = new Transfer
        {
            FromWalletId = from.Id,
            ToWalletId = to.Id,
            AmountCents = amount.Cents,
            Reference = cleanReference,
            InitiatedByUserId = initiatedByUserId,
            IdempotencyKey = idempotencyKey,
            CreatedAtUtc = DateTime.UtcNow
        };

        // Debit first: if the sender can't pay, nothing else happens.
        var debit = from.Debit(amount, transfer.Id, $"Transfer out: {cleanReference}".TrimEnd(' ', ':'));
        var credit = to.Credit(amount, transfer.Id, $"Transfer in: {cleanReference}".TrimEnd(' ', ':'));

        return new TransferResult(transfer, debit, credit);
    }
}

public sealed record TransferResult(Transfer Transfer, LedgerEntry Debit, LedgerEntry Credit);