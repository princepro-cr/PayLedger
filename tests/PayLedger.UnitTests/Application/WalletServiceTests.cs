using PayLedger.Application.Common.Exceptions;
using PayLedger.Application.Wallets;
using PayLedger.Domain.Entities;
using PayLedger.UnitTests.TestSupport;
using Shouldly;
using Xunit;

namespace PayLedger.UnitTests.Application;

public class WalletServiceTests
{
    private readonly TestDbContext _db = new(TestDbContext.NewOptions());
    private readonly WalletService _sut;   // "system under test"
    private readonly User _alice = User.Create("alice@test.com", "Alice", "hash");
    private readonly User _bob = User.Create("bob@test.com", "Bob", "hash");

    public WalletServiceTests()
    {
        _db.Users.AddRange(_alice, _bob);
        _db.SaveChanges();
        _sut = new WalletService(_db);
    }

    [Fact]
    public async Task OpenAsync_UnknownUser_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => _sut.OpenAsync(Guid.NewGuid(), new OpenWalletRequest()));
    }

    [Fact]
    public async Task OpenAsync_KnownUser_CreatesEmptyZarWallet()
    {
        var wallet = await _sut.OpenAsync(_alice.Id, new OpenWalletRequest());

        wallet.Currency.ShouldBe("ZAR");
        wallet.BalanceCents.ShouldBe(0);
        _db.Wallets.Count().ShouldBe(1);
    }

    [Fact]
    public async Task TopUpAsync_OwnWallet_IncreasesBalanceAndSavesLedgerEntry()
    {
        var wallet = await _sut.OpenAsync(_alice.Id, new OpenWalletRequest());

        var entry = await _sut.TopUpAsync(_alice.Id, wallet.Id, new TopUpRequest(15025));

        entry.Type.ShouldBe("TopUp");
        (await _sut.GetAsync(_alice.Id, wallet.Id)).Balance.ShouldBe("ZAR 150.25");
        _db.LedgerEntries.Count().ShouldBe(1);
    }

    [Fact]
    public async Task GetAsync_SomeoneElsesWallet_ThrowsNotFound()
    {
        var alicesWallet = await _sut.OpenAsync(_alice.Id, new OpenWalletRequest());

        await Should.ThrowAsync<NotFoundException>(() => _sut.GetAsync(_bob.Id, alicesWallet.Id));
    }

    [Fact]
    public async Task TopUpAsync_SomeoneElsesWallet_ThrowsNotFoundAndChangesNothing()
    {
        var alicesWallet = await _sut.OpenAsync(_alice.Id, new OpenWalletRequest());

        await Should.ThrowAsync<NotFoundException>(() =>
            _sut.TopUpAsync(_bob.Id, alicesWallet.Id, new TopUpRequest(1000)));

        (await _sut.GetAsync(_alice.Id, alicesWallet.Id)).BalanceCents.ShouldBe(0);
    }

    [Fact]
    public async Task ListAsync_ReturnsOnlyMyWallets()
    {
        await _sut.OpenAsync(_alice.Id, new OpenWalletRequest());
        await _sut.OpenAsync(_alice.Id, new OpenWalletRequest());
        await _sut.OpenAsync(_bob.Id, new OpenWalletRequest());

        (await _sut.ListAsync(_alice.Id)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task GetTransactionsAsync_HugePageSize_IsCappedAt100()
    {
        var wallet = await _sut.OpenAsync(_alice.Id, new OpenWalletRequest());
        await _sut.TopUpAsync(_alice.Id, wallet.Id, new TopUpRequest(100));
        await _sut.TopUpAsync(_alice.Id, wallet.Id, new TopUpRequest(200));

        var page = await _sut.GetTransactionsAsync(_alice.Id, wallet.Id, page: 1, pageSize: 5000);

        page.PageSize.ShouldBe(100);
        page.TotalCount.ShouldBe(2);
        page.Items.Count.ShouldBe(2);
    }
}