namespace PayLedger.Infrastructure.Webhooks;

/// <summary>Bound from the "Webhooks" config section (User Secrets locally, Key Vault in Azure).</summary>
public class WebhookOptions
{
    public const string SectionName = "Webhooks";

    public string? Url { get; set; }
    public string? SigningSecret { get; set; }
}