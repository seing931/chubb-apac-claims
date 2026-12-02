using ChubbApacClaims.Application.Abstractions;
using ChubbApacClaims.Application.Claims;
using ChubbApacClaims.Contracts.Requests;
using ChubbApacClaims.Contracts.Responses;
using ChubbApacClaims.Domain.Claims;
using ChubbApacClaims.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ChubbApacClaims.Controllers
{
    [ApiController]
    [Route("api/claims")]
    public sealed class ClaimsController(
    IClaimRepository repository,
    IClaimEventPublisher eventPublisher) : ControllerBase
    {
        [HttpPost]
        [ProducesResponseType(typeof(ClaimResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ClaimResponse>> Submit(
            [FromBody] SubmitClaimRequest request,
            CancellationToken ct)
        {
            var actorId = Request.Headers["X-Actor-Id"].FirstOrDefault() ?? "claimant-anon";
            var claim = Claim.Submit(
                request.MarketCode,
                request.LineOfBusiness,
                request.PolicyNumber,
                request.Description,
                new Money(request.InitialReserveAmount, request.CurrencyCode),
                actorId,
                DateTimeOffset.UtcNow);

            await repository.AddAsync(claim, ct);
            await eventPublisher.PublishAsync(ToEvent("ClaimSubmitted", claim), ct);

            var response = ToResponse(claim);
            return CreatedAtAction(nameof(GetById), new { id = claim.Id }, response);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ClaimResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ClaimResponse>> GetById(Guid id, CancellationToken ct)
        {
            var claim = await repository.GetByIdAsync(id, ct);
            return claim is null ? NotFound() : Ok(ToResponse(claim));
        }

        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<ClaimResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<ClaimResponse>>> Query(
            [FromQuery] string? marketCode,
            [FromQuery] ClaimStatus? status,
            [FromQuery] string? assigneeId,
            CancellationToken ct)
        {
            var claims = await repository.QueryAsync(marketCode, status, assigneeId, ct);
            return Ok(claims.Select(ToResponse).ToList());
        }

        [HttpPost("{id:guid}/pickup")]
        [ProducesResponseType(typeof(ClaimResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ClaimResponse>> PickUp(
            Guid id,
            [FromBody] PickupClaimRequest request,
            CancellationToken ct)
        {
            var claim = await repository.GetByIdAsync(id, ct);
            if (claim is null) return NotFound();

            var officerId = Request.Headers["X-Actor-Id"].FirstOrDefault() ?? "officer-1";
            claim.EnsureVersion(request.ExpectedVersion);

            var reserve = request.UpdatedReserveAmount.HasValue
                ? new Money(request.UpdatedReserveAmount.Value, claim.EstimatedReserve.CurrencyCode)
                : null;

            claim.PickUp(officerId, reserve, DateTimeOffset.UtcNow);
            await repository.UpdateAsync(claim, ct);
            await eventPublisher.PublishAsync(ToEvent("ClaimPickedUp", claim), ct);

            return Ok(ToResponse(claim));
        }

        [HttpPost("{id:guid}/request-info")]
        [ProducesResponseType(typeof(ClaimResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<ClaimResponse>> RequestInfo(
            Guid id,
            [FromBody] RequestInfoRequest request,
            CancellationToken ct)
        {
            var claim = await repository.GetByIdAsync(id, ct);
            if (claim is null) return NotFound();

            var officerId = Request.Headers["X-Actor-Id"].FirstOrDefault() ?? "officer-1";
            claim.EnsureVersion(request.ExpectedVersion);
            claim.RequestAdditionalInfo(officerId, request.Prompt, DateTimeOffset.UtcNow);

            await repository.UpdateAsync(claim, ct);
            await eventPublisher.PublishAsync(ToEvent("InfoRequested", claim), ct);

            return Ok(ToResponse(claim));
        }

        [HttpPost("{id:guid}/provide-info")]
        [ProducesResponseType(typeof(ClaimResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<ClaimResponse>> ProvideInfo(
            Guid id,
            [FromBody] ProvideInfoRequest request,
            CancellationToken ct)
        {
            var claim = await repository.GetByIdAsync(id, ct);
            if (claim is null) return NotFound();

            var claimantId = Request.Headers["X-Actor-Id"].FirstOrDefault() ?? "claimant-1";
            claim.EnsureVersion(request.ExpectedVersion);
            claim.ProvideAdditionalInfo(claimantId, request.InfoItemId, request.Response, DateTimeOffset.UtcNow);

            await repository.UpdateAsync(claim, ct);
            await eventPublisher.PublishAsync(ToEvent("InfoProvided", claim), ct);

            return Ok(ToResponse(claim));
        }

        [HttpPost("{id:guid}/decide")]
        [ProducesResponseType(typeof(ClaimResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<ClaimResponse>> Decide(
            Guid id,
            [FromBody] DecideClaimRequest request,
            CancellationToken ct)
        {
            var claim = await repository.GetByIdAsync(id, ct);
            if (claim is null) return NotFound();

            var officerId = Request.Headers["X-Actor-Id"].FirstOrDefault() ?? "officer-1";
            claim.EnsureVersion(request.ExpectedVersion);

            var approved = request.ApprovedAmount.HasValue
                ? new Money(request.ApprovedAmount.Value, claim.EstimatedReserve.CurrencyCode)
                : null;

            claim.Decide(officerId, request.Approve, approved, request.Reason, DateTimeOffset.UtcNow);
            await repository.UpdateAsync(claim, ct);
            await eventPublisher.PublishAsync(ToEvent("ClaimDecided", claim), ct);

            return Ok(ToResponse(claim));
        }

        private static ClaimLifecycleEvent ToEvent(string eventType, Claim c) => new(
            Guid.NewGuid(),
            eventType,
            c.Id,
            c.ClaimNumber,
            c.MarketCode,
            c.LineOfBusiness.ToString(),
            c.Status.ToString(),
            c.AssigneeId,
            c.EstimatedReserve.Amount,
            c.EstimatedReserve.CurrencyCode,
            c.ApprovedAmount?.Amount,
            c.Version,
            DateTimeOffset.UtcNow);

        private static ClaimResponse ToResponse(Claim c) => new(
            c.Id,
            c.ClaimNumber,
            c.MarketCode,
            c.LineOfBusiness,
            c.PolicyNumber,
            c.Description,
            c.Status,
            c.AssigneeId,
            c.EstimatedReserve,
            c.ApprovedAmount,
            c.DecisionReason,
            c.Version,
            c.CreatedAt,
            c.UpdatedAt);
    }
}

