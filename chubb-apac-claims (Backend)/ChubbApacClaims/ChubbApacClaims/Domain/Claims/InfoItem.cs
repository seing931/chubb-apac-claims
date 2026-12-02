namespace ChubbApacClaims.Domain.Claims
{
    public sealed record InfoItem(
      Guid Id,
      string Prompt,
      DateTimeOffset RequestedAt,
      string? Response,
      DateTimeOffset? RespondedAt);
}
