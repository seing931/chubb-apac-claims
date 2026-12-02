using ChubbApacClaims.Dtos;

namespace ChubbApacClaims.Services
{
    public interface IEventBroadcaster
    {
        Task BroadcastKafkaEventAsync(KafkaEventDto kafkaEvent, CancellationToken ct = default);
    }
}
