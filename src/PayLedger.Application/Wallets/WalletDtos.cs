using System.ComponentModel.DataAnnotations;
using PayLedger.Domain.Common;

namespace PayLedger.Application.Wallets;

// What the API sends back. DTOs keep entities (and their rules) inside the server.
public sealed record WalletDto(Guid Id, string Currency, long BalanceCents, string Balance, DateTime CreatedAtUtc);

public sealed record LedgerEntryDto(Guid Id, string Type, long AmountCents, long BalanceAfterCents,
    string Description, Guid? TransferId, DateTime CreatedAtUtc);

// What the API receives. [ApiController] checks these attributes and returns 400 automatically.
public sealed record OpenWalletRequest(
    [StringLength(3, MinimumLength = 3)] string Currency = "ZAR");

public sealed record TopUpRequest(
    [Range(TransactionLimits.MinAmountCents, TransactionLimits.MaxAmountCents)] long AmountCents);