using ChubbApacClaims.Domain.Claims;
using ChubbApacClaims.Domain.Common;
using Xunit;

namespace ChubbApacClaims.Tests.Domain
{
    public sealed class ClaimLifecycleTests
    {
        private static readonly DateTimeOffset BaseTime = new(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(8));
        private static Claim CreateSubmittedClaim(decimal reserve = 5000m, string currency = "SGD") =>
            Claim.Submit(
                marketCode: "sg",
                lineOfBusiness: LineOfBusiness.Motor,
                policyNumber: "POL-SG-1001",
                description: "Rear-end collision at PIE",
                initialReserve: new Money(reserve, currency),
                actorId: "claimant-01",
                now: BaseTime);

        [Fact]
        public void Submit_CreatesClaimInSubmittedStatus_WithInitialHistoryAndVersionOne()
        {
            var claim = CreateSubmittedClaim(5000m, "sgd");

            Assert.NotEqual(Guid.Empty, claim.Id);
            Assert.StartsWith("CLM-SG-20261201-", claim.ClaimNumber);
            Assert.Equal("SG", claim.MarketCode);
            Assert.Equal(LineOfBusiness.Motor, claim.LineOfBusiness);
            Assert.Equal("POL-SG-1001", claim.PolicyNumber);
            Assert.Equal(ClaimStatus.Submitted, claim.Status);
            Assert.Equal(5000m, claim.EstimatedReserve.Amount);
            Assert.Equal("SGD", claim.EstimatedReserve.CurrencyCode);
            Assert.Equal(1, claim.Version);
            Assert.Single(claim.History);
            Assert.Equal(ClaimStatus.Submitted, claim.History[0].ToStatus);
        }

        [Fact]
        public void FullApprovalAndSettlementFlow_TransitionsStatusAndIncrementsVersion()
        {
            var claim = CreateSubmittedClaim(10000m, "MYR");

            claim.PickUp("officer-01", new Money(12000m, "MYR"), BaseTime.AddMinutes(5));
            Assert.Equal(ClaimStatus.UnderReview, claim.Status);
            Assert.Equal("officer-01", claim.AssigneeId);
            Assert.Equal(12000m, claim.EstimatedReserve.Amount);
            Assert.Equal(2, claim.Version);

            claim.RequestAdditionalInfo("officer-01", "Please upload police report", BaseTime.AddMinutes(10));
            Assert.Equal(ClaimStatus.InfoRequested, claim.Status);
            Assert.Single(claim.InfoItems);
            Assert.Equal(3, claim.Version);

            var infoItemId = claim.InfoItems[0].Id;
            claim.ProvideAdditionalInfo("claimant-01", infoItemId, "Uploaded police report PDF", BaseTime.AddMinutes(20));
            Assert.Equal(ClaimStatus.UnderReview, claim.Status);
            Assert.Equal("Uploaded police report PDF", claim.InfoItems[0].Response);
            Assert.Equal(4, claim.Version);

            claim.Decide(
                "officer-01",
                approve: true,
                approvedAmount: new Money(9500m, "MYR"),
                reason: "Liability confirmed",
                now: BaseTime.AddMinutes(30));
            Assert.Equal(ClaimStatus.ApprovedForSettlement, claim.Status);
            Assert.Equal(9500m, claim.ApprovedAmount?.Amount);
            Assert.Equal(5, claim.Version);

            claim.MarkSettled("officer-01", BaseTime.AddMinutes(40));
            Assert.Equal(ClaimStatus.Settled, claim.Status);
            Assert.Equal(0m, claim.EstimatedReserve.Amount);
            Assert.Equal(6, claim.Version);
            Assert.Equal(6, claim.History.Count);
        }

        [Fact]
        public void Decide_Reject_ZerosEstimatedReserveAndBlocksSubsequentTransitions()
        {
            var claim = CreateSubmittedClaim(8000m, "SGD");
            claim.PickUp("officer-02", null, BaseTime.AddMinutes(5));

            claim.Decide(
                "officer-02",
                approve: false,
                approvedAmount: null,
                reason: "Policy lapsed prior to incident",
                now: BaseTime.AddMinutes(15));

            Assert.Equal(ClaimStatus.Rejected, claim.Status);
            Assert.Equal(0m, claim.EstimatedReserve.Amount);
            Assert.Null(claim.ApprovedAmount);

            Assert.Throws<DomainException>(() =>
                claim.PickUp("officer-02", null, BaseTime.AddMinutes(20)));
            Assert.Throws<DomainException>(() =>
                claim.MarkSettled("officer-02", BaseTime.AddMinutes(20)));
        }

        [Fact]
        public void Decide_ThrowsDomainException_WhenNotUnderReview()
        {
            var claim = CreateSubmittedClaim();

            Assert.Throws<DomainException>(() =>
                claim.Decide("officer-01", true, new Money(1000m, "SGD"), "Too early", BaseTime.AddMinutes(1)));
        }

        [Fact]
        public void EnsureVersion_ThrowsConcurrencyException_WhenVersionDoesNotMatch()
        {
            var claim = CreateSubmittedClaim();
            claim.PickUp("officer-01", null, BaseTime.AddMinutes(5));

            var ex = Assert.Throws<ConcurrencyException>(() => claim.EnsureVersion(1));
            Assert.Contains("expected 1, current 2", ex.Message);
        }
    }
}




