namespace ChubbApacClaims.Dtos
{
    public record ClaimDto(
       string Id,
       string PolicyNumber,
       string ClaimantName,
       string Market,
       string Line,
       string Status,
       DateOnly IncidentDate,
       string Location,
       string Description,
       decimal EstimatedAmountLocal,
       int FraudScore,
       string? AssigneeId,
       DateTimeOffset SlaDueAt,
       DateTimeOffset UpdatedAt,
       RfiDto? OpenRfi
   );
}
