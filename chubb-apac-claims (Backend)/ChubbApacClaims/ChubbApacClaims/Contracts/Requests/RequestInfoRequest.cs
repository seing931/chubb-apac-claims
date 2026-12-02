using System.ComponentModel.DataAnnotations;

namespace ChubbApacClaims.Contracts.Requests
{
    public sealed record RequestInfoRequest(
    [Range(1, int.MaxValue)] int ExpectedVersion,
    [Required, StringLength(1000, MinimumLength = 3)] string Prompt);
}

