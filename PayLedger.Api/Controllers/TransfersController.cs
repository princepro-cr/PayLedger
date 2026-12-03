using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PayLedger.Api.Infrastructure;
using PayLedger.Application.Abstractions;
using PayLedger.Application.Transfers;

namespace PayLedger.Api.Controllers;

[ApiController]
[Route("api/v1/transfers")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitPolicies.Payments)]

public class TransfersController(ITransferService transfers, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Send money from one of my wallets to any wallet.
    /// Send a new Idempotency-Key (e.g. a GUID) per payment; re-sending the same key never pays twice.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<TransferDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<TransferDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TransferDto>> Create(
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        CreateTransferRequest request,
        CancellationToken ct)
    {
        var outcome = await transfers.CreateAsync(currentUser.UserId, idempotencyKey, request, ct);

        // First time: 201 Created. Same key again: 200 OK with the ORIGINAL result, no money moved.
        return outcome.IsReplay
            ? Ok(outcome.Transfer)
            : StatusCode(StatusCodes.Status201Created, outcome.Transfer);
    }
}