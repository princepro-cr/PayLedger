using PayLedger.Domain.Entities;
using PayLedger.Domain.Enums;
using PayLedger.Domain.Exceptions;
using PayLedger.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace PayLedger.UnitTests.Domain;

public class TransferTests
{
    private static (Wallet From, Wallet To) TwoWallets(long fromBalanceCents)
    {
        var from = Wallet.Open(Guid.NewGuid());
        from.TopUp(Money.FromCents(fromBalanceCents));
        var to = Wallet.Open(Guid.NewGuid());
        return (from, to);
    }

    [Fact]
    public void Execute_ValidTransfer_MovesMoneyWithDoubleEntry()
    {
        var (from, to) = TwoWallets(fromBalanceCents: 10_000);

        var result = Transfer.Execute(from, to, Money.FromCents(4_000),
            from.OwnerId, idempotencyKey: "key-1", reference: "Rent share");

        from.BalanceCents.ShouldBe(6_000);
        to.BalanceCents.ShouldBe(4_000);

        result.Debit.Type.ShouldBe(LedgerEntryType.TransferOut);
        result.Credit.Type.ShouldBe(LedgerEntryType.TransferIn);
        (result.Debit.AmountCents + result.Credit.AmountCents).ShouldBe(0); // double-entry balances out

        result.Debit.TransferId.ShouldBe(result.Transfer.Id);
        result.Credit.TransferId.ShouldBe(result.Transfer.Id);
        result.Transfer.Reference.ShouldBe("Rent share");
    }

    [Fact]
    public void Execute_SameWallet_Throws()
    {
        var (from, _) = TwoWallets(10_000);

        Should.Throw<DomainException>(() =>
            Transfer.Execute(from, from, Money.FromCents(100), from.OwnerId, "key-1", null));
    }

    [Fact]
    public void Execute_InsufficientFunds_ThrowsAndChangesNothing()
    {
        var (from, to) = TwoWallets(fromBalanceCents: 500);

        Should.Throw<InsufficientFundsException>(() =>
            Transfer.Execute(from, to, Money.FromCents(501), from.OwnerId, "key-1", null));

        from.BalanceCents.ShouldBe(500);
        to.BalanceCents.ShouldBe(0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Execute_MissingIdempotencyKey_Throws(string key)
    {
        var (from, to) = TwoWallets(10_000);

        Should.Throw<DomainException>(() =>
            Transfer.Execute(from, to, Money.FromCents(100), from.OwnerId, key, null));
    }

    [Fact]
    public void Execute_ReferenceTooLong_Throws()
    {
        var (from, to) = TwoWallets(10_000);

        Should.Throw<DomainException>(() =>
            Transfer.Execute(from, to, Money.FromCents(100), from.OwnerId, "key-1", new string('x', 141)));
    }
}