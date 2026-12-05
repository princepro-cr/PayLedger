using System.Security.Claims;
using PayLedger.Application.Abstractions;
using PayLedger.Application.Common.Exceptions;

namespace PayLedger.Api.Infrastructure;

/// <summary>
/// The real ICurrentUser: reads the user's id from the "sub" claim of the
/// validated JWT. Replaces the temporary DevCurrentUser - no controller changed.
/// </summary>
public class JwtCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var sub = accessor.HttpContext?.User.FindFirstValue("sub");
            return Guid.TryParse(sub, out var id)
                ? id
                : throw new UnauthorizedException("No valid user in the access token.");
        }
    }
}