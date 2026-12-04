namespace PayLedger.Web.Models;

// The Web project has NO reference to the backend projects (onion rule), so it keeps
// its own copies of the JSON shapes the API sends and receives.

// ----- Requests (what we send) -----
public sealed record RegisterRequest(string Email, string DisplayName, string Password);
public sealed record LoginRequest(string Email, string Password);
public sealed record OpenWalletRequest(string Currency = "ZAR");
public sealed record TopUpRequest(long AmountCents);
public sealed record CreateTransferRequest(Guid FromWalletId, Guid ToWalletId, long AmountCents, string? Reference);

// ----- Responses (what we get back) -----
public sealed record AuthResponse(Guid UserId, string Email, string DisplayName, string AccessToken, DateTime ExpiresAtUtc);
public sealed record WalletDto(Guid Id, string Currency, long BalanceCents, string Balance, DateTime CreatedAtUtc);
public sealed record LedgerEntryDto(Guid Id, string Type, long AmountCents, long BalanceAfterCents,
    string Description, Guid? TransferId, DateTime CreatedAtUtc);
public sealed record TransferDto(Guid TransferId, Guid FromWalletId, Guid ToWalletId, long AmountCents,
    string Reference, long FromBalanceAfterCents, DateTime CreatedAtUtc);
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
