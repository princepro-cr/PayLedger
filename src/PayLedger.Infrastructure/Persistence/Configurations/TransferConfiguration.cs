using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLedger.Domain.Entities;

namespace PayLedger.Infrastructure.Persistence.Configurations;

public class TransferConfiguration : IEntityTypeConfiguration<Transfer>
{
    public void Configure(EntityTypeBuilder<Transfer> builder)
    {
        builder.ToTable("Transfers", t =>
        {
            t.HasCheckConstraint("CK_Transfers_AmountCents_Positive", "[AmountCents] > 0");
            t.HasCheckConstraint("CK_Transfers_DifferentWallets", "[FromWalletId] <> [ToWalletId]");
        });

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Reference).HasMaxLength(140).IsRequired();
        builder.Property(t => t.IdempotencyKey).HasMaxLength(64).IsRequired();

        // The same user can never use the same idempotency key twice:
        // the database itself blocks a double payment.
        builder.HasIndex(t => new { t.InitiatedByUserId, t.IdempotencyKey }).IsUnique();

        builder.HasOne<Wallet>().WithMany().HasForeignKey(t => t.FromWalletId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Wallet>().WithMany().HasForeignKey(t => t.ToWalletId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(t => t.InitiatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}