namespace PayLedger.Infrastructure.Auth;

/// <summary>Bound from the "Jwt" config section. SigningKey is a SECRET (User Secrets / Key Vault).</summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "PayLedger";
    public string Audience { get; set; } = "PayLedger";
    public string SigningKey { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
}