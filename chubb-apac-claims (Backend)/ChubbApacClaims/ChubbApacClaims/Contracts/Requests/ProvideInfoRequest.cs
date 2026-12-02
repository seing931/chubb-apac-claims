using System.ComponentModel.DataAnnotations;

namespace ChubbApacClaims.Contracts.Requests
{
    public sealed record ProvideInfoRequest(
    [Range(1, int.MaxValue)] int ExpectedVersion,
    [Required] Guid InfoItemId,
    [Required, StringLength(2000, MinimumLength = 1)] string Response);
}

