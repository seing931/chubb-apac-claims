using System.Text.Json;
using ChubbApacClaims.Application.Abstractions;
using ChubbApacClaims.Application.Claims;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;

namespace ChubbApacClaims.Infrastructure.Messaging
{
    public sealed class KafkaClaimEventPublisher(
        IProducer<string, string> producer,
        IConfiguration configuration) : IClaimEventPublisher
    {
        private readonly string _topic = configuration["Kafka:ClaimsTopic"] ?? "chubb.apac.claims.lifecycle.v1";

        public async Task PublishAsync(ClaimLifecycleEvent evt, CancellationToken ct)
        {
            var payload = JsonSerializer.Serialize(evt);
            var message = new Message<string, string>
            {
                Key = evt.ClaimId.ToString(),
                Value = payload
            };

            await producer.ProduceAsync(_topic, message, ct);
        }
    }
}
