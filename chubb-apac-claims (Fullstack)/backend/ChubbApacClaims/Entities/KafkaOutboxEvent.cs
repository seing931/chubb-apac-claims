namespace ChubbApacClaims.Entities
{
    public class KafkaOutboxEvent
    {
        public string EventId { get; set; } = default!;
        public string Topic { get; set; } = default!;
        public string PartitionKey { get; set; } = default!;
        public string Market { get; set; } = default!;
        public string PayloadJson { get; set; } = "{}";
        public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
