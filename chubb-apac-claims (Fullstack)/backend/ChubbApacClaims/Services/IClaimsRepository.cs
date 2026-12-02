using ChubbApacClaims.Data;
using ChubbApacClaims.Dtos;
using ChubbApacClaims.Entities;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace ChubbApacClaims.Services
{
    public interface IClaimsRepository
    {
        Task<List<Claim>> GetAllClaimsAsync(CancellationToken ct = default);
        Task<Claim?> GetClaimByIdAsync(string claimId, CancellationToken ct = default);
        Task AddClaimAsync(Claim claim, CancellationToken ct = default);
        Task AddOutboxEventsAsync(IEnumerable<KafkaOutboxEvent> events, CancellationToken ct = default);
        Task SaveChangesAsync(CancellationToken ct = default);
        Task<List<KafkaEventDto>> GetRecentEventsAsync(int take = 50, CancellationToken ct = default);
        Task ClearEventsAsync(CancellationToken ct = default);
    }

    public class SqlClaimsRepository(AppDbContext db) : IClaimsRepository
    {
        public Task<List<Claim>> GetAllClaimsAsync(CancellationToken ct = default)
            => db.Claims
                .Include(c => c.Rfis)
                .OrderByDescending(c => c.UpdatedAt)
                .ToListAsync(ct);

        public Task<Claim?> GetClaimByIdAsync(string claimId, CancellationToken ct = default)
            => db.Claims
                .Include(c => c.Rfis)
                .FirstOrDefaultAsync(c => c.Id == claimId, ct);

        public async Task AddClaimAsync(Claim claim, CancellationToken ct = default)
            => await db.Claims.AddAsync(claim, ct);

        public async Task AddOutboxEventsAsync(IEnumerable<KafkaOutboxEvent> events, CancellationToken ct = default)
            => await db.KafkaEvents.AddRangeAsync(events, ct);

        public Task SaveChangesAsync(CancellationToken ct = default)
            => db.SaveChangesAsync(ct);

        public async Task<List<KafkaEventDto>> GetRecentEventsAsync(int take = 50, CancellationToken ct = default)
        {
            var rows = await db.KafkaEvents
                .OrderByDescending(e => e.OccurredAt)
                .Take(take)
                .ToListAsync(ct);

            return rows.Select(e => new KafkaEventDto(
                e.EventId,
                e.Topic,
                e.PartitionKey,
                e.Market,
                e.OccurredAt,
                JsonDocument.Parse(e.PayloadJson).RootElement.Clone()
            )).ToList();
        }

        public async Task ClearEventsAsync(CancellationToken ct = default)
            => await db.KafkaEvents.ExecuteDeleteAsync(ct);
    }
}
