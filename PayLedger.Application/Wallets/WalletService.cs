using Microsoft.EntityFrameworkCore;
using PayLedger.Application.Abstractions;
using PayLedger.Application.Common.Exceptions;
using PayLedger.Application.Common.Models;
using PayLedger.Domain.Entities;
using PayLedger.Domain.ValueObjects;

namespace PayLedger.Application.Wallets;

public class WalletService(IAppDbContext db) : IWalletService
{
    private const int MaxPageSize = 100;

    public async Task<WalletDto> OpenAsync(Guid userId, OpenWalletRequest request, CancellationToken ct = default)
    {
        if (!await db.Users.AnyAsync(u => u.Id == userId, ct))
            throw new NotFoundException(nameof(User), userId);

        var wallet = Wallet.Open(userId, request.Currency);
        db.Wallets.Add(wallet);
        await db.SaveChangesAsync(ct);

        return wallet.ToDto();
    }

    public async Task<IReadOnlyList<WalletDto>> ListAsync(Guid userId, CancellationToken ct = default)
    {
        var wallets = await db.Wallets
            .AsNoTracking()                       // read-only: faster, no change tracking
            .Where(w => w.OwnerId == userId)      // only MY wallets
            .OrderBy(w => w.CreatedAtUtc)
            .ToListAsync(ct);

        return wallets.Select(w => w.ToDto()).ToList();
    }

    public async Task<WalletDto> GetAsync(Guid userId, Guid walletId, CancellationToken ct = default)
    {
        var wallet = await GetOwnedWalletAsync(userId, walletId, ct);
        return wallet.ToDto();
    }

    public async Task<LedgerEntryDto> TopUpAsync(Guid userId, Guid walletId, TopUpRequest request, CancellationToken ct = default)
    {
        var wallet = await GetOwnedWalletAsync(userId, walletId, ct);

        // The Domain enforces the rules (limits, currency); we just call it.
        var entry = wallet.TopUp(Money.FromCents(request.AmountCents, wallet.Currency));
        db.LedgerEntries.Add(entry);

        // One SaveChanges = one database transaction: balance + ledger entry, or neither.
        await db.SaveChangesAsync(ct);

        return entry.ToDto();
    }

    public async Task<PagedResult<LedgerEntryDto>> GetTransactionsAsync(Guid userId, Guid walletId,
        int page, int pageSize, CancellationToken ct = default)
    {
        await GetOwnedWalletAsync(userId, walletId, ct); // 404 if it isn't yours

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = db.LedgerEntries.AsNoTracking().Where(e => e.WalletId == walletId);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(e => e.CreatedAtUtc)   // newest first (uses our index)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<LedgerEntryDto>(items.Select(e => e.ToDto()).ToList(), page, pageSize, total);
    }

    private async Task<Wallet> GetOwnedWalletAsync(Guid userId, Guid walletId, CancellationToken ct) =>
        await db.Wallets.FirstOrDefaultAsync(w => w.Id == walletId && w.OwnerId == userId, ct)
        ?? throw new NotFoundException(nameof(Wallet), walletId);
}