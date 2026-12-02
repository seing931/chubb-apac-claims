using System.ComponentModel.DataAnnotations;

namespace ChubbApacClaims.Contracts.Requests
{
    public sealed record DecideClaimRequest(
    [Range(1, int.MaxValue)] int ExpectedVersion,
    bool Approve,
    [Range(0, 100_000_000)] decimal? ApprovedAmount,
    [Required, StringLength(1000, MinimumLength = 3)] string Reason);
}

