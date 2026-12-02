using ChubbApacClaims.Application.Abstractions;
using ChubbApacClaims.Application.Claims;

namespace ChubbApacClaims.Infrastructure.Messaging
{
    public sealed class NoOpClaimEventPublisher : IClaimEventPublisher
    {
        public Task PublishAsync(ClaimLifecycleEvent evt, CancellationToken ct) =>
            Task.CompletedTask;
    }
}
