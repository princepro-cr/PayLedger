using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PayLedger.Application.Abstractions;
using PayLedger.Application.Transfers;

namespace PayLedger.Infrastructure.Webhooks;

/// <summary>
/// Sends a signed "transfer.completed" event to the partner URL.
/// The receiver recomputes the HMAC with the shared secret to prove the message
/// really came from us and was not changed on the way.
/// </summary>
public class WebhookPublisher(HttpClient http, IOptions<WebhookOptions> options, ILogger<WebhookPublisher> logger)
    : IWebhookPublisher
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task PublishTransferCompletedAsync(TransferDto transfer, CancellationToken ct = default)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Url) || string.IsNullOrWhiteSpace(settings.SigningSecret))
        {
            logger.LogInformation("Webhooks not configured; skipping transfer {TransferId}", transfer.TransferId);
            return;
        }

        var body = JsonSerializer.Serialize(new
        {
            id = Guid.NewGuid(),                 // event id: lets the receiver ignore duplicates
            type = "transfer.completed",
            createdAtUtc = DateTime.UtcNow,
            data = transfer
        }, Json);

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var signature = Sign(settings.SigningSecret, $"{timestamp}.{body}");

        using var request = new HttpRequestMessage(HttpMethod.Post, settings.Url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-PayLedger-Timestamp", timestamp);   // stops old messages being replayed
        request.Headers.Add("X-PayLedger-Signature", $"sha256={signature}");

        try
        {
            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            logger.LogInformation("Webhook sent for transfer {TransferId}", transfer.TransferId);
        }
        catch (Exception ex)
        {
            // The money has already moved; a partner being down must not undo or fail the transfer.
            logger.LogWarning(ex, "Webhook failed for transfer {TransferId}", transfer.TransferId);
        }
    }

    public static string Sign(string secret, string payload)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}