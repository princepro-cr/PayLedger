using PayLedger.Application.Abstractions;
using PayLedger.Infrastructure.Persistence;

namespace PayLedger.Api.Infrastructure;

/// <summary>
/// TEMPORARY: pretends every request comes from the demo user.
/// In Phase 4 we swap this for a version that reads the user from the JWT token,
/// and no controller or service has to change.
/// </summary>
public class DevCurrentUser(AppDbContext db) : ICurrentUser
{
    public Guid UserId => db.Users
        .Where(u => u.Email == DevDataSeeder.DemoEmail)
        .Select(u => u.Id)
        .Single();
}