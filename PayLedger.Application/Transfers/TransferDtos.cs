using System.ComponentModel.DataAnnotations;
using PayLedger.Domain.Common;

namespace PayLedger.Application.Transfers;

public sealed record CreateTransferRequest(
    Guid FromWalletId,
    Guid ToWalletId,
    [Range(TransactionLimits.MinAmountCents, TransactionLimits.MaxAmountCents)] long AmountCents,
    [StringLength(TransactionLimits.MaxReferenceLength)] string? Reference);

public sealed record TransferDto(Guid TransferId, Guid FromWalletId, Guid ToWalletId, long AmountCents,
    string Reference, long FromBalanceAfterCents, DateTime CreatedAtUtc);

/// <summary>IsReplay = true when this idempotency key was already used, so no money moved this time.</summary>
public sealed record TransferOutcome(TransferDto Transfer, bool IsReplay);