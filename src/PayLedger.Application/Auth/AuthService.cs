using Microsoft.EntityFrameworkCore;
using PayLedger.Application.Abstractions;
using PayLedger.Application.Common.Exceptions;
using PayLedger.Domain.Entities;

namespace PayLedger.Application.Auth;

public class AuthService(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens) : IAuthService
{
    // Same message for "no such user" and "wrong password", so attackers can't
    // use the login form to find out which emails are registered.
    private const string InvalidCredentials = "Invalid email or password.";

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("An account with this email already exists.");

        var user = User.Create(email, request.DisplayName, hasher.Hash(request.Password));
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return ToResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || !hasher.Verify(user.PasswordHash, request.Password))
            throw new UnauthorizedException(InvalidCredentials);

        return ToResponse(user);
    }

    private AuthResponse ToResponse(User user)
    {
        var token = tokens.CreateToken(user);
        return new AuthResponse(user.Id, user.Email, user.DisplayName, token.Token, token.ExpiresAtUtc);
    }
}