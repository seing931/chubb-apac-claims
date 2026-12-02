namespace ChubbApacClaims.Data.Enums
{
    public enum ApacMarket
    {
        SG,
        HK,
        MY,
        TH,
        AU,
        JP
    }

    public enum ClaimLine
    {
        MOTOR,
        PROPERTY
    }

    public enum ClaimStatus
    {
        SUBMITTED,
        TRIAGE,
        RFI_PENDING,
        UNDER_ASSESSMENT,
        SETTLED,
        REJECTED
    }
}
