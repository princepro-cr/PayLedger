using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLedger.Domain.Entities;

namespace PayLedger.Infrastructure.Persistence.Configurations;

public class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("Wallets", t =>
            t.HasCheckConstraint("CK_Wallets_BalanceCents_NotNegative", "[BalanceCents] >= 0"));

        builder.HasKey(w => w.Id);
        builder.Property(w => w.Id).ValueGeneratedNever();

        builder.Property(w => w.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false).IsRequired();
        builder.Property(w => w.BalanceCents).IsRequired();

        // SQL Server rowversion: changes on every update. If two requests load the
        // same wallet and both save, the second one fails instead of overwriting.
        builder.Property(w => w.RowVersion).IsRowVersion();

        // Balance is calculated from BalanceCents + Currency, so it is not a column.
        builder.Ignore(w => w.Balance);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(w => w.OwnerId)
            .OnDelete(DeleteBehavior.Restrict); // never delete money by accident

        builder.HasIndex(w => w.OwnerId);
    }
}