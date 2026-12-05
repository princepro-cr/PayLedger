using Microsoft.AspNetCore.Identity;
using PayLedger.Application.Abstractions;
using PayLedger.Domain.Entities;

namespace PayLedger.Infrastructure.Auth;

/// <summary>
/// Wraps ASP.NET Core Identity's hasher: PBKDF2 with HMAC-SHA512, a random salt
/// and 100,000 iterations. We never store or log the real password.
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(string password) => _inner.HashPassword(null!, password);

    public bool Verify(string hashedPassword, string providedPassword) =>
        _inner.VerifyHashedPassword(null!, hashedPassword, providedPassword) != PasswordVerificationResult.Failed;
}