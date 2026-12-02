namespace ChubbApacClaims.Dtos
{
    public record RfiDto(
     string RfiId,
     string Prompt,
     DateTimeOffset RequestedAt
 );
}
