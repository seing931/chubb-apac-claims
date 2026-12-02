namespace ChubbApacClaims.Domain.Common
{
    public sealed record Money(decimal Amount, string CurrencyCode)
    {
        public Money EnsurePositiveOrZero()
        {
            if (Amount < 0)
                throw new DomainException("Amount cannot be negative.");
            if (string.IsNullOrWhiteSpace(CurrencyCode) || CurrencyCode.Length != 3)
                throw new DomainException("CurrencyCode must be a 3-letter ISO code.");
            return this with { CurrencyCode = CurrencyCode.ToUpperInvariant() };
        }
    }
}
