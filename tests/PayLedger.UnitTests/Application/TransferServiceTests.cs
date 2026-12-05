using PayLedger.Application.Common.Exceptions;
using PayLedger.Application.Transfers;
using PayLedger.Domain.Entities;
using PayLedger.Domain.Exceptions;
using PayLedger.Domain.ValueObjects;
using PayLedger.UnitTests.TestSupport;
using Shouldly;
using Xunit;

namespace PayLedger.UnitTests.Application;

public class TransferServiceTests
{
    private readonly TestDbContext _db = new(TestDbContext.NewOptions());
    private readonly FakeWebhookPublisher _webhooks = new();
    private readonly TransferService _sut;
    private readonly User _alice = User.Create("alice@test.com", "Alice", "hash");
    private readonly User _bob = User.Create("bob@test.com", "Bob", "hash");
    private readonly Wallet _alicesWallet;
    private readonly Wallet _bobsWallet;

    public TransferServiceTests()
    {
        _alicesWallet = Wallet.Open(_alice.Id);
        _bobsWallet = Wallet.Open(_bob.Id);
        var topUp = _alicesWallet.TopUp(Money.FromCents(10_000)); // Alice starts with R100

        _db.Users.AddRange(_alice, _bob);
        _db.Wallets.AddRange(_alicesWallet, _bobsWallet);
        _db.LedgerEntries.Add(topUp);
        _db.SaveChanges();

        _sut = new TransferService(_db, _webhooks);
    }

    private CreateTransferRequest AliceToBob(long cents) =>
        new(_alicesWallet.Id, _bobsWallet.Id, cents, "Test");

    [Fact]
    public async Task CreateAsync_ValidTransfer_MovesMoneyAndPublishesWebhook()
    {
        var outcome = await _sut.CreateAsync(_alice.Id, "key-1", AliceToBob(2_500));

        outcome.IsReplay.ShouldBeFalse();
        outcome.Transfer.FromBalanceAfterCents.ShouldBe(7_500);
        _alicesWallet.BalanceCents.ShouldBe(7_500);
        _bobsWallet.BalanceCents.ShouldBe(2_500);
        _db.Transfers.Count().ShouldBe(1);
        _db.LedgerEntries.Count().ShouldBe(3); // 1 top-up + debit + credit
        _webhooks.Sent.ShouldHaveSingleItem().TransferId.ShouldBe(outcome.Transfer.TransferId);
    }

    [Fact]
    public async Task CreateAsync_SameKeySameRequest_ReturnsReplayWithoutMovingMoneyAgain()
    {
        var first = await _sut.CreateAsync(_alice.Id, "key-1", AliceToBob(2_500));

        var second = await _sut.CreateAsync(_alice.Id, "key-1", AliceToBob(2_500));

        second.IsReplay.ShouldBeTrue();
        second.Transfer.TransferId.ShouldBe(first.Transfer.TransferId);
        _alicesWallet.BalanceCents.ShouldBe(7_500);   // charged once, not twice
        _db.Transfers.Count().ShouldBe(1);
        _webhooks.Sent.Count.ShouldBe(1);             // no second webhook
    }

    [Fact]
    public async Task CreateAsync_SameKeyDifferentAmount_ThrowsConflict()
    {
        await _sut.CreateAsync(_alice.Id, "key-1", AliceToBob(2_500));

        await Should.ThrowAsync<ConflictException>(() => _sut.CreateAsync(_alice.Id, "key-1", AliceToBob(9_999)));
    }

    [Fact]
    public async Task CreateAsync_SameKeyDifferentUser_IsIndependent()
    {
        // Keys are per user: Bob using "key-1" has nothing to do with Alice's "key-1".
        await _sut.CreateAsync(_alice.Id, "key-1", AliceToBob(2_500));

        var bobsTransfer = await _sut.CreateAsync(_bob.Id, "key-1",
            new CreateTransferRequest(_bobsWallet.Id, _alicesWallet.Id, 500, "Back"));

        bobsTransfer.IsReplay.ShouldBeFalse();
    }

    [Fact]
    public async Task CreateAsync_FromSomeoneElsesWallet_ThrowsNotFound()
    {
        // Bob tries to spend Alice's money.
        await Should.ThrowAsync<NotFoundException>(() => _sut.CreateAsync(_bob.Id, "key-1", AliceToBob(100)));

        _alicesWallet.BalanceCents.ShouldBe(10_000);
    }

    [Fact]
    public async Task CreateAsync_InsufficientFunds_ThrowsAndSendsNoWebhook()
    {
        await Should.ThrowAsync<InsufficientFundsException>(() => _sut.CreateAsync(_alice.Id, "key-1", AliceToBob(10_001)));

        _db.Transfers.Count().ShouldBe(0);
        _webhooks.Sent.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_MissingIdempotencyKey_ThrowsDomainException(string key)
    {
        await Should.ThrowAsync<DomainException>(() => _sut.CreateAsync(_alice.Id, key, AliceToBob(100)));
    }

    [Fact]
    public async Task CreateAsync_UnknownRecipientWallet_ThrowsNotFound()
    {
        var request = new CreateTransferRequest(_alicesWallet.Id, Guid.NewGuid(), 100, null);

        await Should.ThrowAsync<NotFoundException>(() => _sut.CreateAsync(_alice.Id, "key-1", request));
    }
}