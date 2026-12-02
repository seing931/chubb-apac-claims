using ChubbApacClaims.Domain.Claims;

namespace ChubbApacClaims.Application.Abstractions
{
    public interface IClaimRepository
    {
        Task AddAsync(Claim claim, CancellationToken ct);
        Task<Claim?> GetByIdAsync(Guid id, CancellationToken ct);
        Task<IReadOnlyList<Claim>> QueryAsync(
            string? marketCode,
            ClaimStatus? status,
            string? assigneeId,
            CancellationToken ct);
        Task UpdateAsync(Claim claim, CancellationToken ct);
    }
}


