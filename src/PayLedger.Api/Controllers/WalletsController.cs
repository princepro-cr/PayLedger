using Microsoft.AspNetCore.Mvc;
using PayLedger.Application.Abstractions;
using PayLedger.Application.Common.Models;
using PayLedger.Application.Wallets;

namespace PayLedger.Api.Controllers;

[ApiController]
[Route("api/v1/wallets")]
[Produces("application/json")]
public class WalletsController(IWalletService wallets, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>List my wallets.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WalletDto>>> List(CancellationToken ct) =>
        Ok(await wallets.ListAsync(currentUser.UserId, ct));

    /// <summary>Open a new wallet (ZAR by default).</summary>
    [HttpPost]
    [ProducesResponseType<WalletDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WalletDto>> Open(OpenWalletRequest request, CancellationToken ct)
    {
        var wallet = await wallets.OpenAsync(currentUser.UserId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = wallet.Id }, wallet);
    }

    /// <summary>Get one of my wallets with its balance.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<WalletDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WalletDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await wallets.GetAsync(currentUser.UserId, id, ct));

    /// <summary>Add money to one of my wallets (simulated card payment).</summary>
    [HttpPost("{id:guid}/top-ups")]
    [ProducesResponseType<LedgerEntryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LedgerEntryDto>> TopUp(Guid id, TopUpRequest request, CancellationToken ct)
    {
        var entry = await wallets.TopUpAsync(currentUser.UserId, id, request, ct);
        return CreatedAtAction(nameof(Get), new { id }, entry);
    }

    /// <summary>My wallet's transactions, newest first.</summary>
    [HttpGet("{id:guid}/transactions")]
    [ProducesResponseType<PagedResult<LedgerEntryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<LedgerEntryDto>>> Transactions(
        Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Ok(await wallets.GetTransactionsAsync(currentUser.UserId, id, page, pageSize, ct));
}