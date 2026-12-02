using System.Text.Json;

namespace ChubbApacClaims.Dtos
{
    public record KafkaEventDto(
        string EventId,
        string Topic,
        string PartitionKey,
        string Market,
        DateTimeOffset Timestamp,
        JsonElement Payload
    );
}
