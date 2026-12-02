namespace ChubbApacClaims.Domain.Common
{
    public sealed class ConcurrencyException(string message) : Exception(message);
}
