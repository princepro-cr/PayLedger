using Microsoft.EntityFrameworkCore;
using PayLedger.Application.Abstractions;
using PayLedger.Application.Common.Exceptions;
using PayLedger.Domain.Entities;
using PayLedger.Domain.Exceptions;
using PayLedger.Domain.ValueObjects;

namespace PayLedger.Application.Transfers;

//  the service now also receives IWebhookPublisher
public class TransferService(IAppDbContext db, IWebhookPublisher webhooks) : ITransferService
{
    public async Task<TransferOutcome> CreateAsync(Guid userId, string idempotencyKey,
        CreateTransferRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 64)
            throw new DomainException("The Idempotency-Key header is required (max 64 characters).");

        // 1. Seen this key before? Then don't move money again.
        var replay = await FindPreviousAsync(userId, idempotencyKey, request, ct);
        if (replay is not null)
            return replay;

        // 2. Load the wallets. The sender's wallet must be MINE; the receiver can be anyone's.
        var from = await db.Wallets.FirstOrDefaultAsync(w => w.Id == request.FromWalletId && w.OwnerId == userId, ct)
                   ?? throw new NotFoundException(nameof(Wallet), request.FromWalletId);
        var to = await db.Wallets.FirstOrDefaultAsync(w => w.Id == request.ToWalletId, ct)
                 ?? throw new NotFoundException(nameof(Wallet), request.ToWalletId);

        // 3. The Domain moves the money (debit + credit) and checks every rule.
        var result = Transfer.Execute(from, to, Money.FromCents(request.AmountCents, from.Currency),
            userId, idempotencyKey, request.Reference);

        db.Transfers.Add(result.Transfer);
        db.LedgerEntries.Add(result.Debit);
        db.LedgerEntries.Add(result.Credit);

        // 4. ONE SaveChanges = ONE database transaction: 2 balances + 1 transfer + 2 entries, or nothing.
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException)
        {
            // Two identical requests arrived at the same moment: the unique index let only one through.
            var winner = await FindPreviousAsync(userId, idempotencyKey, request, ct);
            if (winner is not null)
                return winner;
            throw;
        }

        //  build the DTO, send the webhook, then return
        var dto = ToDto(result.Transfer, result.Debit.BalanceAfterCents);

        // 5. Tell the partner system - only for NEW transfers, never for replays.
        await webhooks.PublishTransferCompletedAsync(dto, ct);

        return new TransferOutcome(dto, IsReplay: false);
    }

    private async Task<TransferOutcome?> FindPreviousAsync(Guid userId, string key,
        CreateTransferRequest request, CancellationToken ct)
    {
        var existing = await db.Transfers.AsNoTracking()
            .FirstOrDefaultAsync(t => t.InitiatedByUserId == userId && t.IdempotencyKey == key, ct);
        if (existing is null)
            return null;

        // Same key but a different payment? That's a client bug, so refuse it.
        if (existing.FromWalletId != request.FromWalletId ||
            existing.ToWalletId != request.ToWalletId ||
            existing.AmountCents != request.AmountCents)
            throw new ConflictException("This Idempotency-Key was already used for a different transfer.");

        var balanceAfter = await db.LedgerEntries.AsNoTracking()
            .Where(e => e.TransferId == existing.Id && e.WalletId == existing.FromWalletId)
            .Select(e => e.BalanceAfterCents)
            .FirstAsync(ct);

        return new TransferOutcome(ToDto(existing, balanceAfter), IsReplay: true);
    }

    private static TransferDto ToDto(Transfer t, long fromBalanceAfterCents) =>
        new(t.Id, t.FromWalletId, t.ToWalletId, t.AmountCents, t.Reference, fromBalanceAfterCents, t.CreatedAtUtc);
}