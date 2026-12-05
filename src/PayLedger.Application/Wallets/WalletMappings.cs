using PayLedger.Domain.Entities;

namespace PayLedger.Application.Wallets;

internal static class WalletMappings
{
    public static WalletDto ToDto(this Wallet w) =>
        new(w.Id, w.Currency, w.BalanceCents, w.Balance.ToString(), w.CreatedAtUtc);

    public static LedgerEntryDto ToDto(this LedgerEntry e) =>
        new(e.Id, e.Type.ToString(), e.AmountCents, e.BalanceAfterCents, e.Description, e.TransferId, e.CreatedAtUtc);
}