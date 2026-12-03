using Microsoft.EntityFrameworkCore;
using PayLedger.Domain.Entities;

namespace PayLedger.Infrastructure.Persistence;

/// <summary>
/// TEMPORARY (Development only): creates one demo user so we can try the API
/// before login exists. Deleted in Phase 4.
/// </summary>
public static class DevDataSeeder
{
    public const string DemoEmail = "demo@payledger.local";

    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync(u => u.Email == DemoEmail))
            return;

        db.Users.Add(User.Create(DemoEmail, "Demo User", "not-a-real-password-hash"));
        await db.SaveChangesAsync();
    }
}