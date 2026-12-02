using ChubbApacClaims.Domain.Claims;
using ChubbApacClaims.Domain.Common;

namespace ChubbApacClaims.Contracts.Responses
{
    public sealed record ClaimResponse(
    Guid Id,
    string ClaimNumber,
    string MarketCode,
    LineOfBusiness LineOfBusiness,
    string PolicyNumber,
    string Description,
    ClaimStatus Status,
    string? AssigneeId,
    Money EstimatedReserve,
    Money? ApprovedAmount,
    string? DecisionReason,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
}

