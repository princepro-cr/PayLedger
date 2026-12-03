using Microsoft.EntityFrameworkCore;
using PayLedger.Domain.Entities;

namespace PayLedger.Application.Abstractions;

/// <summary>
/// What the Application layer needs from a database.
/// Infrastructure implements it; Application never sees SQL Server.
/// </summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Wallet> Wallets { get; }
    DbSet<Transfer> Transfers { get; }
    DbSet<LedgerEntry> LedgerEntries { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}