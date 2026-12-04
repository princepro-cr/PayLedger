using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PayLedger.Web.Models;

namespace PayLedger.Web.Services;

/// <summary>
/// Typed HttpClient: the ONLY place the UI talks to the PayLedger API.
/// Pages call these methods; they never build URLs, headers or JSON themselves.
/// </summary>
public sealed class PayLedgerApiClient(HttpClient http, UserSession session)
{
    // ----- Health -----
    public async Task<bool> IsApiHealthyAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await http.GetAsync("health", ct);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false; // API not running / wrong URL
        }
    }

    // ----- Auth -----
    public Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/v1/auth/register", request, ct: ct);

    public Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/v1/auth/login", request, ct: ct);

    // ----- Wallets -----
    public Task<List<WalletDto>> GetWalletsAsync(CancellationToken ct = default) =>
        SendAsync<List<WalletDto>>(HttpMethod.Get, "api/v1/wallets", ct: ct);

    public Task<WalletDto> OpenWalletAsync(CancellationToken ct = default) =>
        SendAsync<WalletDto>(HttpMethod.Post, "api/v1/wallets", new OpenWalletRequest(), ct: ct);

    public Task<LedgerEntryDto> TopUpAsync(Guid walletId, long amountCents, CancellationToken ct = default) =>
        SendAsync<LedgerEntryDto>(HttpMethod.Post, $"api/v1/wallets/{walletId}/top-ups", new TopUpRequest(amountCents), ct: ct);

    public Task<PagedResult<LedgerEntryDto>> GetTransactionsAsync(Guid walletId, int page = 1, int pageSize = 20,
        CancellationToken ct = default) =>
        SendAsync<PagedResult<LedgerEntryDto>>(HttpMethod.Get,
            $"api/v1/wallets/{walletId}/transactions?page={page}&pageSize={pageSize}", ct: ct);

    // ----- Transfers -----
    /// <summary>Create the idempotency key ONCE per payment and reuse it if you retry.</summary>
    public Task<TransferDto> TransferAsync(CreateTransferRequest request, string idempotencyKey,
        CancellationToken ct = default) =>
        SendAsync<TransferDto>(HttpMethod.Post, "api/v1/transfers", request,
            headers: new() { ["Idempotency-Key"] = idempotencyKey }, ct: ct);

    // ----- One place for tokens, JSON and errors -----
    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null,
        Dictionary<string, string>? headers = null, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, url);

        if (body is not null)
            request.Content = JsonContent.Create(body);

        var wasSignedIn = session.IsSignedIn;
        if (wasSignedIn)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        foreach (var (name, value) in headers ?? [])
            request.Headers.Add(name, value);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException)
        {
            // API not running or wrong BaseUrl: one friendly error, so every page handles it the same way.
            throw new ApiException(0, "Can't reach the PayLedger API. Is it running?");
        }
        using var _ = response;

        // Token expired or rejected: sign out everywhere; the layout sends the user to Sign in.
        if (response.StatusCode == HttpStatusCode.Unauthorized && wasSignedIn)
            session.SignOut();

        if (!response.IsSuccessStatusCode)
            throw await ToApiExceptionAsync(response, ct);

        return (await response.Content.ReadFromJsonAsync<T>(ct))!;
    }

    /// <summary>Turns the API's ProblemDetails JSON into a friendly message.</summary>
    private static async Task<ApiException> ToApiExceptionAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;
        var message = status switch
        {
            401 => "Please sign in again.",
            429 => "Too many requests. Please wait a minute and try again.",
            _ => $"Something went wrong ({status})."
        };

        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var root = json.RootElement;

            if (root.TryGetProperty("errors", out var errors))           // 400 validation errors
                message = string.Join(" ", errors.EnumerateObject()
                    .SelectMany(e => e.Value.EnumerateArray().Select(m => m.GetString())));
            else if (root.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } d)
                message = d;
            else if (root.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } t)
                message = t;
        }
        catch (JsonException)
        {
            // Body wasn't JSON: keep the default message.
        }

        return new ApiException(status, message);
    }
}
