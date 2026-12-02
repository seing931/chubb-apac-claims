using ChubbApacClaims.Application.Claims;
using ChubbApacClaims.Application.Exposure;

namespace ChubbApacClaims.Application.Abstractions
{
    public interface IExposureProjectionStore
    {
        Task<bool> TryMarkProcessedAsync(Guid eventId, CancellationToken ct);
        Task ApplyAsync(ClaimLifecycleEvent evt, CancellationToken ct);
        Task<IReadOnlyList<ExposureBucket>> GetExposureAsync(string? marketCode, CancellationToken ct);
    }
}
