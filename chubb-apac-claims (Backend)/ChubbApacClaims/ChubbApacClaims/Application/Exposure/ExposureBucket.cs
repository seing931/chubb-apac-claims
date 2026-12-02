namespace ChubbApacClaims.Application.Exposure
{
    public sealed record ExposureBucket(
      string MarketCode,
      string CurrencyCode,
      string LineOfBusiness,
      int OpenClaimsCount,
      decimal TotalReserveExposure);
}
