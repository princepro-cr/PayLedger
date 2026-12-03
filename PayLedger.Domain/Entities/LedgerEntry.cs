using PayLedger.Domain.Common;
using PayLedger.Domain.Enums;

namespace PayLedger.Domain.Entities;

/// <summary>
/// One line on a wallet's statement. Never changed after it is written.
/// AmountCents is positive for money in, negative for money out.
/// </summary>
public class LedgerEntry : Entity
{
    public Guid WalletId { get; private set; }
    public LedgerEntryType Type { get; private set; }
    public long AmountCents { get; private set; }
    public long BalanceAfterCents { get; private set; }
    public Guid? TransferId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    private LedgerEntry() { } // needed by EF Core

    // internal: only code inside PayLedger.Domain (the Wallet) can create entries
    internal static LedgerEntry Create(Guid walletId, LedgerEntryType type, long amountCents,
        long balanceAfterCents, Guid? transferId, string description) => new()
        {
            WalletId = walletId,
            Type = type,
            AmountCents = amountCents,
            BalanceAfterCents = balanceAfterCents,
            TransferId = transferId,
            Description = description,
            CreatedAtUtc = DateTime.UtcNow
        };
}