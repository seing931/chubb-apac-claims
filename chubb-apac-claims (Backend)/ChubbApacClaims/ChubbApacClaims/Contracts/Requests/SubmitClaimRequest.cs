using System.ComponentModel.DataAnnotations;
using ChubbApacClaims.Domain.Claims;

namespace ChubbApacClaims.Contracts.Requests
{
    public sealed record SubmitClaimRequest(
    [Required, StringLength(3, MinimumLength = 2)] string MarketCode,
    [Required] LineOfBusiness LineOfBusiness,
    [Required, StringLength(50, MinimumLength = 3)] string PolicyNumber,
    [Required, StringLength(2000, MinimumLength = 5)] string Description,
    [Range(0, 100_000_000)] decimal InitialReserveAmount,
    [Required, StringLength(3, MinimumLength = 3)] string CurrencyCode);
}

