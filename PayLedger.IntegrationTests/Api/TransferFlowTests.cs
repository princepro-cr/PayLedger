using System.Net;
using System.Net.Http.Json;
using PayLedger.Application.Common.Models;
using PayLedger.Application.Transfers;
using PayLedger.Application.Wallets;
using PayLedger.IntegrationTests.TestSupport;
using Shouldly;

namespace PayLedger.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class TransferFlowTests(ApiFactory factory)
{
    [Fact]
    public async Task Transfer_moves_money_writes_ledger_and_sends_webhook()
    {
        // Arrange: Alice has R500, Bob has an empty wallet
        var alice = await factory.CreateSignedInClientAsync("Alice");
        var bob = await factory.CreateSignedInClientAsync("Bob");
        var aliceWallet = await alice.OpenWalletAsync();
        var bobWallet = await bob.OpenWalletAsync();
        await alice.TopUpAsync(aliceWallet.Id, 50_000);

        // Act: Alice pays Bob R150
        var response = await alice.TransferAsync(aliceWallet.Id, bobWallet.Id, 15_000);

        // Assert: 201, both balances right, ledger has both entries, partner was told
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var transfer = await response.Content.ReadFromJsonAsync<TransferDto>();
        transfer!.FromBalanceAfterCents.ShouldBe(35_000);

        (await alice.GetWalletAsync(aliceWallet.Id)).BalanceCents.ShouldBe(35_000);
        (await bob.GetWalletAsync(bobWallet.Id)).BalanceCents.ShouldBe(15_000);

        var history = await alice.GetFromJsonAsync<PagedResult<LedgerEntryDto>>(
            $"/api/v1/wallets/{aliceWallet.Id}/transactions");
        history!.Items.Select(e => e.Type).ShouldBe(["TransferOut", "TopUp"]); // newest first

        factory.Webhooks.Sent.ShouldContain(w => w.TransferId == transfer.TransferId);
    }

    [Fact]
    public async Task Same_idempotency_key_twice_pays_only_once()
    {
        var alice = await factory.CreateSignedInClientAsync();
        var from = await alice.OpenWalletAsync();
        var to = await alice.OpenWalletAsync();
        await alice.TopUpAsync(from.Id, 10_000);
        var key = Guid.NewGuid().ToString();

        var first = await alice.TransferAsync(from.Id, to.Id, 2_500, key);
        var retry = await alice.TransferAsync(from.Id, to.Id, 2_500, key);  // e.g. the network dropped

        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        retry.StatusCode.ShouldBe(HttpStatusCode.OK);
        var firstBody = await first.Content.ReadFromJsonAsync<TransferDto>();
        var retryBody = await retry.Content.ReadFromJsonAsync<TransferDto>();
        retryBody!.TransferId.ShouldBe(firstBody!.TransferId);

        (await alice.GetWalletAsync(from.Id)).BalanceCents.ShouldBe(7_500); // NOT 5_000
    }

    [Fact]
    public async Task Transfer_more_than_balance_returns_422_and_moves_nothing()
    {
        var alice = await factory.CreateSignedInClientAsync();
        var from = await alice.OpenWalletAsync();
        var to = await alice.OpenWalletAsync();
        await alice.TopUpAsync(from.Id, 1_000);

        var response = await alice.TransferAsync(from.Id, to.Id, 5_000);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await alice.GetWalletAsync(from.Id)).BalanceCents.ShouldBe(1_000);
        (await alice.GetWalletAsync(to.Id)).BalanceCents.ShouldBe(0);
    }

    [Fact]
    public async Task Cannot_spend_from_someone_elses_wallet()
    {
        var alice = await factory.CreateSignedInClientAsync();
        var mallory = await factory.CreateSignedInClientAsync("Mallory");
        var aliceWallet = await alice.OpenWalletAsync();
        var malloryWallet = await mallory.OpenWalletAsync();
        await alice.TopUpAsync(aliceWallet.Id, 10_000);

        // Mallory tries to pull money out of Alice's wallet
        var response = await mallory.TransferAsync(aliceWallet.Id, malloryWallet.Id, 10_000);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound); // don't even reveal it exists
        (await alice.GetWalletAsync(aliceWallet.Id)).BalanceCents.ShouldBe(10_000);
    }

    [Fact]
    public async Task Parallel_transfers_never_overspend()
    {
        // R300 in the wallet, 5 payments of R100 fired at the same time
        var alice = await factory.CreateSignedInClientAsync();
        var from = await alice.OpenWalletAsync();
        var to = await alice.OpenWalletAsync();
        await alice.TopUpAsync(from.Id, 30_000);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => alice.TransferAsync(from.Id, to.Id, 10_000)));

        // Every request either succeeded, lost a concurrency race (409), or hit insufficient funds (422)
        responses.ShouldAllBe(r =>
            r.StatusCode == HttpStatusCode.Created ||
            r.StatusCode == HttpStatusCode.Conflict ||
            r.StatusCode == HttpStatusCode.UnprocessableEntity);

        var succeeded = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        succeeded.ShouldBeInRange(1, 3);

        // The money adds up exactly: no lost updates, never negative
        var fromBalance = (await alice.GetWalletAsync(from.Id)).BalanceCents;
        var toBalance = (await alice.GetWalletAsync(to.Id)).BalanceCents;
        fromBalance.ShouldBe(30_000 - succeeded * 10_000);
        toBalance.ShouldBe(succeeded * 10_000);
        fromBalance.ShouldBeGreaterThanOrEqualTo(0);
    }
}