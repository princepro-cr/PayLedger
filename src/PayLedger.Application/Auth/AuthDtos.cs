using System.ComponentModel.DataAnnotations;

namespace PayLedger.Application.Auth;

public sealed record RegisterRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(100, MinimumLength = 2)] string DisplayName,
    [Required, StringLength(128, MinimumLength = 10)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public sealed record AuthResponse(Guid UserId, string Email, string DisplayName, string AccessToken, DateTime ExpiresAtUtc);