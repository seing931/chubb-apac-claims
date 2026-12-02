using ChubbApacClaims.Application.Claims;
using ChubbApacClaims.Infrastructure.Persistence;
using Xunit;

namespace ChubbApacClaims.Tests.Infrastructure
{
    public sealed class InMemoryExposureProjectionStoreTests
    {
        private static readonly DateTimeOffset OccurredAt = new(2026, 12, 1, 12, 0, 0, TimeSpan.FromHours(8));

        private static ClaimLifecycleEvent BuildEvent(
            Guid eventId,
            Guid claimId,
            string eventType,
            string status,
            string marketCode,
            string currencyCode,
            string lineOfBusiness,
            decimal reserveAmount,
            int version) =>
            new(
                EventId: eventId,
                EventType: eventType,
                ClaimId: claimId,
                ClaimNumber: $"CLM-{marketCode}-0001",
                MarketCode: marketCode,
                LineOfBusiness: lineOfBusiness,
                Status: status,
                AssigneeId: "officer-01",
                ReserveAmount: reserveAmount,
                CurrencyCode: currencyCode,
                ApprovedAmount: null,
                Version: version,
                OccurredAt: OccurredAt);

        [Fact]
        public async Task TryMarkProcessedAsync_DeduplicatesIdenticalEventIds()
        {
            var store = new InMemoryExposureProjectionStore();
            var duplicateEventId = Guid.NewGuid();

            var firstResult = await store.TryMarkProcessedAsync(duplicateEventId, CancellationToken.None);
            var secondResult = await store.TryMarkProcessedAsync(duplicateEventId, CancellationToken.None);

            Assert.True(firstResult);
            Assert.False(secondResult);
        }

        [Fact]
        public async Task ApplyAsync_AggregatesOpenExposureAndExcludesTerminalClaims()
        {
            var store = new InMemoryExposureProjectionStore();
            var ct = CancellationToken.None;

            var claimA = Guid.NewGuid();
            var claimB = Guid.NewGuid();
            var claimC = Guid.NewGuid();

            await store.ApplyAsync(BuildEvent(Guid.NewGuid(), claimA, "ClaimSubmitted", "Submitted", "SG", "SGD", "Motor", 4000m, 1), ct);
            await store.ApplyAsync(BuildEvent(Guid.NewGuid(), claimB, "ClaimPickedUp", "UnderReview", "SG", "SGD", "Motor", 6000m, 2), ct);
            await store.ApplyAsync(BuildEvent(Guid.NewGuid(), claimC, "ClaimSubmitted", "Submitted", "SG", "SGD", "Motor", 3000m, 1), ct);
            await store.ApplyAsync(BuildEvent(Guid.NewGuid(), claimC, "ClaimSettled", "Settled", "SG", "SGD", "Motor", 0m, 2), ct);

            var buckets = await store.GetExposureAsync(marketCode: "SG", ct);
            var bucket = Assert.Single(buckets, b => b.LineOfBusiness == "Motor");

            Assert.Equal("SG", bucket.MarketCode);
            Assert.Equal("SGD", bucket.CurrencyCode);
            Assert.Equal("Motor", bucket.LineOfBusiness);
            Assert.Equal(2, bucket.OpenClaimsCount);
            Assert.Equal(10000m, bucket.TotalReserveExposure);
        }
    }
}


