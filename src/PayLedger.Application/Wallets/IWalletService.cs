using PayLedger.Application.Common.Models;

namespace PayLedger.Application.Wallets;

public interface IWalletService
{
    Task<WalletDto> OpenAsync(Guid userId, OpenWalletRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<WalletDto>> ListAsync(Guid userId, CancellationToken ct = default);
    Task<WalletDto> GetAsync(Guid userId, Guid walletId, CancellationToken ct = default);
    Task<LedgerEntryDto> TopUpAsync(Guid userId, Guid walletId, TopUpRequest request, CancellationToken ct = default);
    Task<PagedResult<LedgerEntryDto>> GetTransactionsAsync(Guid userId, Guid walletId, int page, int pageSize, CancellationToken ct = default);
}