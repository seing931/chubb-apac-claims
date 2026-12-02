using ChubbApacClaims.Application.Abstractions;
using ChubbApacClaims.Domain.Claims;
using System.Collections.Concurrent;

namespace ChubbApacClaims.Infrastructure.Persistence
{
    public sealed class InMemoryClaimRepository : IClaimRepository
    {
        private readonly ConcurrentDictionary<Guid, Claim> _claims = new();

        public Task AddAsync(Claim claim, CancellationToken ct)
        {
            _claims[claim.Id] = claim;
            return Task.CompletedTask;
        }

        public Task<Claim?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            _claims.TryGetValue(id, out var claim);
            return Task.FromResult(claim);
        }

        public Task<IReadOnlyList<Claim>> QueryAsync(
            string? marketCode,
            ClaimStatus? status,
            string? assigneeId,
            CancellationToken ct)
        {
            var query = _claims.Values.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(marketCode))
            {
                var normalizedMarket = marketCode.Trim().ToUpperInvariant();
                query = query.Where(c => c.MarketCode == normalizedMarket);
            }

            if (status.HasValue)
                query = query.Where(c => c.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(assigneeId))
                query = query.Where(c => string.Equals(c.AssigneeId, assigneeId.Trim(), StringComparison.OrdinalIgnoreCase));

            IReadOnlyList<Claim> result = query
                .OrderByDescending(c => c.UpdatedAt)
                .ToList();

            return Task.FromResult(result);
        }

        public Task UpdateAsync(Claim claim, CancellationToken ct)
        {
            _claims[claim.Id] = claim;
            return Task.CompletedTask;
        }
    }
}


