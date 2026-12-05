using PayLedger.Application.Abstractions;
using PayLedger.Application.Transfers;

namespace PayLedger.UnitTests.TestSupport;

/// <summary>A test double: records what would have been sent instead of calling HTTP.</summary>
public class FakeWebhookPublisher : IWebhookPublisher
{
    public List<TransferDto> Sent { get; } = [];

    public Task PublishTransferCompletedAsync(TransferDto transfer, CancellationToken ct = default)
    {
        Sent.Add(transfer);
        return Task.CompletedTask;
    }
}