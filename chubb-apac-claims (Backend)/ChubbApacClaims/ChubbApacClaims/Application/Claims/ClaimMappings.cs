using ChubbApacClaims.Application.Claims;
using ChubbApacClaims.Domain.Claims;

namespace ChubbApacClaims.Application;

public static class ClaimMappings
{
    public static ClaimLifecycleEvent ToLifecycleEvent(this Claim claim, string eventType, DateTimeOffset occurredAt) =>
        new(
            Guid.NewGuid(),
            eventType,
            claim.Id,
            claim.ClaimNumber,
            claim.MarketCode,
            claim.LineOfBusiness.ToString(),
            claim.Status.ToString(),
            claim.AssigneeId,
            claim.EstimatedReserve.Amount,
            claim.EstimatedReserve.CurrencyCode,
            claim.ApprovedAmount?.Amount,
            claim.Version,
            occurredAt);
}