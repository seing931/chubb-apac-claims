using System.ComponentModel.DataAnnotations;

namespace ChubbApacClaims.Contracts.Requests
{
    public sealed record PickupClaimRequest(
    [Range(1, int.MaxValue)] int ExpectedVersion,
    [Range(0, 100_000_000)] decimal? UpdatedReserveAmount);
}

