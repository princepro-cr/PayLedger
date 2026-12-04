using PayLedger.Web.Models;

namespace PayLedger.Web.Services;

/// <summary>
/// Who is signed in, for ONE browser tab (Blazor Server gives each tab its own scope).
/// The JWT stays on the server, it is never sent to the browser.
/// </summary>
public sealed class UserSession
{
    public string? AccessToken { get; private set; }
    public string? DisplayName { get; private set; }
    public string? Email { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }

    public bool IsSignedIn => AccessToken is not null && DateTime.UtcNow < ExpiresAtUtc;

    /// <summary>Raised on sign in / sign out so the menu can redraw.</summary>
    public event Action? Changed;

    /// <summary>"Thabo Mokoena" -> "TM" for the avatar circle.</summary>
    public string Initials => string.Concat((DisplayName ?? "?")
        .Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));

    public void SignIn(AuthResponse auth)
    {
        AccessToken = auth.AccessToken;
        DisplayName = auth.DisplayName;
        Email = auth.Email;
        ExpiresAtUtc = auth.ExpiresAtUtc;
        Changed?.Invoke();
    }

    public void SignOut()
    {
        AccessToken = null;
        DisplayName = null;
        Email = null;
        Changed?.Invoke();
    }
}
