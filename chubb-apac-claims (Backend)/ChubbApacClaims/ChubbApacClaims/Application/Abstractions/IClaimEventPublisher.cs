using ChubbApacClaims.Application.Claims;

namespace ChubbApacClaims.Application.Abstractions
{
    public interface IClaimEventPublisher
    {
        Task PublishAsync(ClaimLifecycleEvent evt, CancellationToken ct);
    }
}