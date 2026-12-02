namespace ChubbApacClaims.Domain.Claims
{
    public sealed record StatusHistoryEntry(
     ClaimStatus? FromStatus,
     ClaimStatus ToStatus,
     string ActorId,
     string ActorRole,
     string? Note,
     DateTimeOffset ChangedAt);
}
