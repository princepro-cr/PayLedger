using System.Net.Http.Headers;
using System.Net.Http.Json;
using PayLedger.Application.Auth;
using PayLedger.Application.Transfers;
using PayLedger.Application.Wallets;

namespace PayLedger.IntegrationTests.TestSupport;

/// <summary>Small helpers so each test reads like a story: register, open wallet, top up, pay.</summary>
public static class ApiTestExtensions
{
    /// <summary>Registers a brand-new user and returns an HttpClient that sends their JWT.</summary>
    public static async Task<HttpClient> CreateSignedInClientAsync(this ApiFactory factory, string name = "Test User")
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@test.local";

        var response = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, name, "Sup3r-Secret-Pass"));
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    public static async Task<WalletDto> OpenWalletAsync(this HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/wallets", new OpenWalletRequest("ZAR"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<WalletDto>())!;
    }

    public static async Task TopUpAsync(this HttpClient client, Guid walletId, long amountCents)
    {
        var response = await client.PostAsJsonAsync($"/api/v1/wallets/{walletId}/top-ups", new TopUpRequest(amountCents));
        response.EnsureSuccessStatusCode();
    }

    public static async Task<WalletDto> GetWalletAsync(this HttpClient client, Guid walletId) =>
        (await client.GetFromJsonAsync<WalletDto>($"/api/v1/wallets/{walletId}"))!;

    /// <summary>Sends a transfer. Pass the same key twice to test idempotency.</summary>
    public static Task<HttpResponseMessage> TransferAsync(this HttpClient client,
        Guid fromWalletId, Guid toWalletId, long amountCents, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/transfers")
        {
            Content = JsonContent.Create(new CreateTransferRequest(fromWalletId, toWalletId, amountCents, "Test payment"))
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey ?? Guid.NewGuid().ToString());
        return client.SendAsync(request);
    }
}