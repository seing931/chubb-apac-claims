namespace ChubbApacClaims.Dtos.Request
{
    // --- API Request / Response Contracts ---
    public record SubmitFnolRequest(
     string PolicyNumber,
     string ClaimantName,
     string Market,
     string Line,
     DateOnly IncidentDate,
     string Location,
     string Description,
     decimal EstimatedAmountLocal
 );
}
