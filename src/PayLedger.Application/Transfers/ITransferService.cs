namespace PayLedger.Application.Transfers;

public interface ITransferService
{
    Task<TransferOutcome> CreateAsync(Guid userId, string idempotencyKey, CreateTransferRequest request,
        CancellationToken ct = default);
}