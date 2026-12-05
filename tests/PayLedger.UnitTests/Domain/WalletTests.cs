using PayLedger.Domain.Entities;
using PayLedger.Domain.Enums;
using PayLedger.Domain.Exceptions;
using PayLedger.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace PayLedger.UnitTests.Domain;

public class WalletTests
{
    private static Wallet NewWallet(long startingCents = 0)
    {
        var wallet = Wallet.Open(Guid.NewGuid());
        if (startingCents > 0)
            wallet.TopUp(Money.FromCents(startingCents));
        return wallet;
    }

    [Fact]
    public void Open_NewWallet_HasZeroBalance()
    {
        var wallet = NewWallet();

        wallet.BalanceCents.ShouldBe(0);
        wallet.Currency.ShouldBe("ZAR");
    }

    [Fact]
    public void Open_EmptyOwner_Throws()
    {
        Should.Throw<DomainException>(() => Wallet.Open(Guid.Empty));
    }

    [Fact]
    public void TopUp_ValidAmount_IncreasesBalanceAndReturnsEntry()
    {
        var wallet = NewWallet();

        var entry = wallet.TopUp(Money.FromCents(10_000));

        wallet.BalanceCents.ShouldBe(10_000);
        entry.Type.ShouldBe(LedgerEntryType.TopUp);
        entry.AmountCents.ShouldBe(10_000);
        entry.BalanceAfterCents.ShouldBe(10_000);
        entry.WalletId.ShouldBe(wallet.Id);
    }

    [Fact]
    public void TopUp_Zero_Throws()
    {
        Should.Throw<DomainException>(() => NewWallet().TopUp(Money.Zero()));
    }

    [Fact]
    public void TopUp_AboveLimit_Throws()
    {
        Should.Throw<DomainException>(() => NewWallet().TopUp(Money.FromCents(5_000_001)));
    }

    [Fact]
    public void TopUp_WrongCurrency_Throws()
    {
        Should.Throw<DomainException>(() => NewWallet().TopUp(Money.FromCents(100, "USD")));
    }

    [Fact]
    public void Debit_EnoughFunds_DecreasesBalanceWithNegativeEntry()
    {
        var wallet = NewWallet(startingCents: 10_000);

        var entry = wallet.Debit(Money.FromCents(2_500), Guid.NewGuid(), "Rent");

        wallet.BalanceCents.ShouldBe(7_500);
        entry.Type.ShouldBe(LedgerEntryType.TransferOut);
        entry.AmountCents.ShouldBe(-2_500);
        entry.BalanceAfterCents.ShouldBe(7_500);
    }

    [Fact]
    public void Debit_MoreThanBalance_ThrowsAndLeavesBalanceUnchanged()
    {
        var wallet = NewWallet(startingCents: 1_000);

        Should.Throw<InsufficientFundsException>(() =>
            wallet.Debit(Money.FromCents(1_001), Guid.NewGuid(), "Too much"));

        wallet.BalanceCents.ShouldBe(1_000);
    }

    [Fact]
    public void Debit_ExactBalance_LeavesZero()
    {
        var wallet = NewWallet(startingCents: 1_000);

        wallet.Debit(Money.FromCents(1_000), Guid.NewGuid(), "All of it");

        wallet.BalanceCents.ShouldBe(0);
    }
}