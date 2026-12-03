using PayLedger.Application.Transfers;

namespace PayLedger.Application.Abstractions;

/// <summary>Tells partner systems that something happened (enterprise integration).</summary>
public interface IWebhookPublisher
{
    Task PublishTransferCompletedAsync(TransferDto transfer, CancellationToken ct = default);
}