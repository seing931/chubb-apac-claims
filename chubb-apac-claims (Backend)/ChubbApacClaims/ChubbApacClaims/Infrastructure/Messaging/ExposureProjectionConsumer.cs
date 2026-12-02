using ChubbApacClaims.Application;
using ChubbApacClaims.Application.Abstractions;
using ChubbApacClaims.Application.Claims;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace ChubbApacClaims.Infrastructure.Messaging
{
    public sealed class ExposureProjectionConsumer(
     IConsumer<string, string> consumer,
     IExposureProjectionStore projectionStore,
     IConfiguration configuration,
     ILogger<ExposureProjectionConsumer> logger) : BackgroundService
    {
        private readonly string _topic = configuration["Kafka:ClaimsTopic"] ?? "chubb.apac.claims.lifecycle.v1";

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();
            consumer.Subscribe(_topic);

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    ConsumeResult<string, string>? result = null;

                    try
                    {
                        result = consumer.Consume(stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (ConsumeException ex)
                    {
                        logger.LogWarning(ex, "Kafka consume error on topic {Topic}", _topic);
                        continue;
                    }

                    if (result?.Message?.Value is null)
                        continue;

                    var evt = JsonSerializer.Deserialize<ClaimLifecycleEvent>(result.Message.Value);
                    if (evt is null)
                    {
                        logger.LogWarning("Skipping null ClaimLifecycleEvent payload at offset {Offset}", result.Offset);
                        continue;
                    }

                    var isNewEvent = await projectionStore.TryMarkProcessedAsync(evt.EventId, stoppingToken);
                    if (!isNewEvent)
                        continue;

                    await projectionStore.ApplyAsync(evt, stoppingToken);
                    consumer.StoreOffset(result);
                }
            }
            finally
            {
                consumer.Close();
            }
        }
    }
}
