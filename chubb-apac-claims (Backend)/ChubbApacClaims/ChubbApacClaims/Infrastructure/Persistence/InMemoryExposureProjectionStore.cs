using System.Collections.Concurrent;
using ChubbApacClaims.Application.Abstractions;
using ChubbApacClaims.Application.Claims;
using ChubbApacClaims.Application.Exposure;

namespace ChubbApacClaims.Infrastructure.Persistence
{
    public sealed class InMemoryExposureProjectionStore : IExposureProjectionStore
    {
        private sealed record BucketKey(string MarketCode, string CurrencyCode, string LineOfBusiness);

        private readonly object _lock = new();
        private readonly ConcurrentDictionary<Guid, byte> _processedEventIds = new();
        private readonly Dictionary<Guid, ClaimLifecycleEvent> _latestByClaimId = [];
        private readonly Dictionary<BucketKey, ExposureBucket> _buckets = [];

        public Task<bool> TryMarkProcessedAsync(Guid eventId, CancellationToken ct) =>
            Task.FromResult(_processedEventIds.TryAdd(eventId, 0));

        public Task ApplyAsync(ClaimLifecycleEvent evt, CancellationToken ct)
        {
            lock (_lock)
            {
                // Ignore out-of-order older versions for the same claim
                if (_latestByClaimId.TryGetValue(evt.ClaimId, out var existing) && existing.Version > evt.Version)
                    return Task.CompletedTask;

                _latestByClaimId[evt.ClaimId] = evt;
                RebuildBucketsLocked();
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ExposureBucket>> GetExposureAsync(string? marketCode, CancellationToken ct)
        {
            lock (_lock)
            {
                var items = _buckets.Values.AsEnumerable();
                if (!string.IsNullOrWhiteSpace(marketCode))
                {
                    var normalized = marketCode.Trim().ToUpperInvariant();
                    items = items.Where(b => b.MarketCode == normalized);
                }

                IReadOnlyList<ExposureBucket> result = items
                    .OrderBy(b => b.MarketCode)
                    .ThenBy(b => b.LineOfBusiness)
                    .ThenBy(b => b.CurrencyCode)
                    .ToList();

                return Task.FromResult(result);
            }
        }

        private void RebuildBucketsLocked()
        {
            _buckets.Clear();

            foreach (var latest in _latestByClaimId.Values)
            {
                var isOpen = latest.Status is not ("Rejected" or "Settled");
                var reserve = isOpen ? latest.ReserveAmount : 0m;
                var openCount = isOpen ? 1 : 0;

                var key = new BucketKey(latest.MarketCode, latest.CurrencyCode, latest.LineOfBusiness);
                if (_buckets.TryGetValue(key, out var current))
                {
                    _buckets[key] = current with
                    {
                        OpenClaimsCount = current.OpenClaimsCount + openCount,
                        TotalReserveExposure = current.TotalReserveExposure + reserve
                    };
                }
                else
                {
                    _buckets[key] = new ExposureBucket(
                        latest.MarketCode,
                        latest.CurrencyCode,
                        latest.LineOfBusiness,
                        openCount,
                        reserve);
                }
            }
        }
    }
}


