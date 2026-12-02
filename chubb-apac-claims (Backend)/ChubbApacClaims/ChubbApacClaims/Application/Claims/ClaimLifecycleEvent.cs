namespace ChubbApacClaims.Application.Claims
{
    public sealed record ClaimLifecycleEvent(
        Guid EventId,
        string EventType,
        Guid ClaimId,
        string ClaimNumber,
        string MarketCode,
        string LineOfBusiness,
        string Status,
        string? AssigneeId,
        decimal ReserveAmount,
        string CurrencyCode,
        decimal? ApprovedAmount,
        int Version,
        DateTimeOffset OccurredAt);
}
