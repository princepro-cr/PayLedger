using Microsoft.EntityFrameworkCore;
using PayLedger.Application.Abstractions;
using PayLedger.Domain.Entities;

namespace PayLedger.UnitTests.TestSupport;

/// <summary>
/// A fast, in-memory stand-in for the real AppDbContext. Each test gets its own
/// database name, so tests never affect each other. (The real SQL rules, such as unique
/// indexes and rowversion, are tested later by the integration tests.)
/// </summary>
public class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<Transfer> Transfers => Set<Transfer>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Wallet>().Ignore(w => w.Balance);
    }

    public static DbContextOptions<TestDbContext> NewOptions() =>
        new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
}