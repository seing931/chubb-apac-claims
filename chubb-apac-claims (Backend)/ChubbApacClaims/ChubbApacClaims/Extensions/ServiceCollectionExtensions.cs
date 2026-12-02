using ChubbApacClaims.Application.Abstractions;
using ChubbApacClaims.Infrastructure.Messaging;
using ChubbApacClaims.Infrastructure.Persistence;
using Confluent.Kafka;

namespace ChubbApacClaims.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddClaimsBackend(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddSingleton<IClaimRepository, InMemoryClaimRepository>();
            services.AddSingleton<IExposureProjectionStore, InMemoryExposureProjectionStore>();

            var kafkaEnabled = configuration.GetValue<bool>("Kafka:Enabled");

            if (kafkaEnabled)
            {
                var bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "127.0.0.1:9092";

                services.AddSingleton<IProducer<string, string>>(_ =>
                    new ProducerBuilder<string, string>(new ProducerConfig
                    {
                        BootstrapServers = bootstrapServers,
                        Acks = Acks.All,
                        EnableIdempotence = true
                    }).Build());

                services.AddSingleton<IConsumer<string, string>>(_ =>
                    new ConsumerBuilder<string, string>(new ConsumerConfig
                    {
                        BootstrapServers = bootstrapServers,
                        GroupId = "claims-exposure-projection-v1",
                        AutoOffsetReset = AutoOffsetReset.Earliest,
                        EnableAutoCommit = true,
                        EnableAutoOffsetStore = false
                    }).Build());

                services.AddScoped<IClaimEventPublisher, KafkaClaimEventPublisher>();
                services.AddHostedService<ExposureProjectionConsumer>();
            }
            else
            {
                services.AddScoped<IClaimEventPublisher, NoOpClaimEventPublisher>();
            }

            return services;
        }
    }
}

