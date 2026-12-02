using ChubbApacClaims.Dtos;
using ChubbApacClaims.Services;
using Microsoft.AspNetCore.SignalR;

namespace ChubbApacClaims.Hubs
{
    public class SignalREventBroadcaster(IHubContext<ClaimsEventsHub> hubContext) : IEventBroadcaster
    {
        public Task BroadcastKafkaEventAsync(KafkaEventDto kafkaEvent, CancellationToken ct = default)
            => hubContext.Clients.All.SendAsync("KafkaEventReceived", kafkaEvent, ct);
    }
}
