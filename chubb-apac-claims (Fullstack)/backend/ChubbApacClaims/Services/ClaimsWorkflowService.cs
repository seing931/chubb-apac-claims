using ChubbApacClaims.Data.Enums;
using ChubbApacClaims.Dtos;
using ChubbApacClaims.Dtos.Request;
using ChubbApacClaims.Entities;
using System.Text.Json;

namespace ChubbApacClaims.Services
{
    public class ClaimsWorkflowService(IClaimsRepository repository,IEventBroadcaster broadcaster)
    {
        public async Task<List<ClaimDto>> GetClaimsAsync(CancellationToken ct = default)
        {
            var claims = await repository.GetAllClaimsAsync(ct);
            return claims.Select(ToDto).ToList();
        }

        public async Task<ClaimDto> SubmitFnolAsync(SubmitFnolRequest req, CancellationToken ct = default)
        {
            var market = Enum.Parse<ApacMarket>(req.Market, ignoreCase: true);
            var line = Enum.Parse<ClaimLine>(req.Line, ignoreCase: true);
            var now = DateTimeOffset.UtcNow;

            var claim = new Claim
            {
                Id = $"CLM-{market}-{Random.Shared.Next(10000, 99999)}",
                PolicyNumber = req.PolicyNumber.Trim(),
                ClaimantName = req.ClaimantName.Trim(),
                Market = market,
                Line = line,
                Status = ClaimStatus.TRIAGE,
                IncidentDate = req.IncidentDate,
                Location = req.Location.Trim(),
                Description = req.Description.Trim(),
                EstimatedAmountLocal = req.EstimatedAmountLocal,
                FraudScore = req.EstimatedAmountLocal > 30000 ? 48 : Random.Shared.Next(8, 28),
                SlaDueAt = now.AddHours(24),
                CreatedAt = now,
                UpdatedAt = now
            };

            var fnolEvent = CreateEvent("claims.fnol.submitted", claim.Id, claim.Market.ToString(), now, new
            {
                claimId = claim.Id,
                policyNumber = claim.PolicyNumber,
                line = claim.Line.ToString(),
                estimatedAmountLocal = claim.EstimatedAmountLocal
            });

            var triageEvent = CreateEvent("claims.triage.scored", claim.Id, claim.Market.ToString(), now, new
            {
                claimId = claim.Id,
                fraudScore = claim.FraudScore,
                slaDueAt = claim.SlaDueAt
            });

            await repository.AddClaimAsync(claim, ct);
            await repository.AddOutboxEventsAsync([fnolEvent.Entity, triageEvent.Entity], ct);
            await repository.SaveChangesAsync(ct);

            await broadcaster.BroadcastKafkaEventAsync(fnolEvent.Dto, ct);
            await broadcaster.BroadcastKafkaEventAsync(triageEvent.Dto, ct);

            return ToDto(claim);
        }

        public async Task<ClaimDto?> AssignClaimAsync(string claimId, AssignRequest req, CancellationToken ct = default)
        {
            var claim = await repository.GetClaimByIdAsync(claimId, ct);
            if (claim is null) return null;

            claim.AssignTo(req.AssigneeId, DateTimeOffset.UtcNow);
            await repository.SaveChangesAsync(ct);
            return ToDto(claim);
        }

        public async Task<ClaimDto?> IssueRfiAsync(string claimId, IssueRfiRequest req, CancellationToken ct = default)
        {
            var claim = await repository.GetClaimByIdAsync(claimId, ct);
            if (claim is null) return null;

            var now = DateTimeOffset.UtcNow;
            var rfi = claim.IssueRfi(req.Prompt, now);

            var rfiEvent = CreateEvent("claims.rfi.requested", claim.Id, claim.Market.ToString(), now, new
            {
                claimId = claim.Id,
                rfiId = rfi.RfiId,
                prompt = rfi.Prompt
            });

            await repository.AddOutboxEventsAsync([rfiEvent.Entity], ct);
            await repository.SaveChangesAsync(ct);
            await broadcaster.BroadcastKafkaEventAsync(rfiEvent.Dto, ct);

            return ToDto(claim);
        }

        public async Task<ClaimDto?> FulfillRfiAsync(string claimId, FulfillRfiRequest req, CancellationToken ct = default)
        {
            var claim = await repository.GetClaimByIdAsync(claimId, ct);
            if (claim is null) return null;

            var now = DateTimeOffset.UtcNow;
            var fulfilled = claim.FulfillOpenRfi(req.Response, now);

            var fulfilledEvent = CreateEvent("claims.rfi.fulfilled", claim.Id, claim.Market.ToString(), now, new
            {
                claimId = claim.Id,
                rfiId = fulfilled?.RfiId,
                response = req.Response.Trim()
            });

            await repository.AddOutboxEventsAsync([fulfilledEvent.Entity], ct);
            await repository.SaveChangesAsync(ct);
            await broadcaster.BroadcastKafkaEventAsync(fulfilledEvent.Dto, ct);

            return ToDto(claim);
        }

        public async Task<ClaimDto?> DecideClaimAsync(string claimId, DecideClaimRequest req, CancellationToken ct = default)
        {
            var claim = await repository.GetClaimByIdAsync(claimId, ct);
            if (claim is null) return null;

            var decision = Enum.Parse<ClaimStatus>(req.Decision, ignoreCase: true);
            var now = DateTimeOffset.UtcNow;
            claim.Decide(decision, now);

            var decisionEvent = CreateEvent("claims.decision.issued", claim.Id, claim.Market.ToString(), now, new
            {
                claimId = claim.Id,
                decision = claim.Status.ToString(),
                amountLocal = claim.EstimatedAmountLocal
            });

            await repository.AddOutboxEventsAsync([decisionEvent.Entity], ct);
            await repository.SaveChangesAsync(ct);
            await broadcaster.BroadcastKafkaEventAsync(decisionEvent.Dto, ct);

            return ToDto(claim);
        }

        public Task<List<KafkaEventDto>> GetEventsAsync(CancellationToken ct = default)
            => repository.GetRecentEventsAsync(50, ct);

        public Task ClearEventsAsync(CancellationToken ct = default)
            => repository.ClearEventsAsync(ct);

        private static (KafkaOutboxEvent Entity, KafkaEventDto Dto) CreateEvent(
            string topic,
            string partitionKey,
            string market,
            DateTimeOffset timestamp,
            object payload)
        {
            var eventId = $"evt_{Guid.NewGuid().ToString("N")[..8]}";
            var json = JsonSerializer.Serialize(payload);
            var element = JsonDocument.Parse(json).RootElement.Clone();

            var entity = new KafkaOutboxEvent
            {
                EventId = eventId,
                Topic = topic,
                PartitionKey = partitionKey,
                Market = market,
                PayloadJson = json,
                OccurredAt = timestamp
            };

            var dto = new KafkaEventDto(eventId, topic, partitionKey, market, timestamp, element);
            return (entity, dto);
        }

        private static ClaimDto ToDto(Claim claim)
        {
            var open = claim.OpenRfi;
            return new ClaimDto(
                claim.Id,
                claim.PolicyNumber,
                claim.ClaimantName,
                claim.Market.ToString(),
                claim.Line.ToString(),
                claim.Status.ToString(),
                claim.IncidentDate,
                claim.Location,
                claim.Description,
                claim.EstimatedAmountLocal,
                claim.FraudScore,
                claim.AssigneeId,
                claim.SlaDueAt,
                claim.UpdatedAt,
                open is null ? null : new RfiDto(open.RfiId, open.Prompt, open.RequestedAt)
            );
        }
    }
}
