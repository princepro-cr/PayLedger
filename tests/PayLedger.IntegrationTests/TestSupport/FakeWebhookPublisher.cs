using System.Collections.Concurrent;
using PayLedger.Application.Abstractions;
using PayLedger.Application.Transfers;

namespace PayLedger.IntegrationTests.TestSupport;

/// <summary>Records webhooks instead of calling a real partner over HTTP.</summary>
public sealed class FakeWebhookPublisher : IWebhookPublisher
{
    public ConcurrentQueue<TransferDto> Sent { get; } = new();

    public Task PublishTransferCompletedAsync(TransferDto transfer, CancellationToken ct = default)
    {
        Sent.Enqueue(transfer);
        return Task.CompletedTask;
    }
}