using System.Text.Json;
using GymOccupancy.Models;
using RabbitMQ.Client;
using System.Diagnostics;

namespace GymOccupancy.Services;

public class RabbitMqReceiver : BackgroundService
{
    private readonly IServiceScopeFactory scopeFactory;
    private readonly Dictionary<Guid, List<(bool Saved, double Ms)>> perfRuns = new();

    public RabbitMqReceiver(IServiceScopeFactory scopeFactory)
    {
        this.scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken){
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? throw new InvalidOperationException("Nenustatytas RABBITMQ_HOST."),
            UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? throw new InvalidOperationException("Nenustatytas RABBITMQ_USER."),
            Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? throw new InvalidOperationException("Nenustatytas RABBITMQ_PASSWORD.")
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.QueueDeclare("visit-events", true, false, false, null);

        while (!stoppingToken.IsCancellationRequested)
        {
            var message = channel.BasicGet("visit-events", false);

            if (message == null)
            {
                await Task.Delay(50, stoppingToken);
                continue;
            }

            var receivedAt = Stopwatch.GetTimestamp();

            try
            {
                using var payload = JsonDocument.Parse(message.Body);
                var visitEvent = payload.RootElement.Deserialize<VisitEvent>();
                
                if (visitEvent == null)
                {
                    throw new JsonException("Pranešime nėra įvykio.");
                }

                using var scope = scopeFactory.CreateScope();

                var processor = scope.ServiceProvider
                    .GetRequiredService<EventProcessor>();

                var result = await processor.ProcessAsync(
                    visitEvent.CompanyId, visitEvent);

                var processingMs = Stopwatch.GetElapsedTime(receivedAt).TotalMilliseconds;
                var completedAtUtc = DateTimeOffset.UtcNow;

                if (payload.RootElement.TryGetProperty("RunId", out var runId) &&
                    runId.ValueKind == JsonValueKind.String &&
                    runId.TryGetGuid(out var testRun) &&
                    payload.RootElement.TryGetProperty("SentAtUtc", out var sentAt) &&
                    sentAt.ValueKind == JsonValueKind.String &&
                    sentAt.TryGetDateTimeOffset(out var sentAtUtc))
                {
                    Console.WriteLine("PERF " + JsonSerializer.Serialize(new
                    {
                        RunId = testRun,
                        visitEvent.EventId,
                        visitEvent.ClubId,
                        Saved = result == "Įvykis priimtas.",
                        ProcessingMs = processingMs,
                        EndToEndMs = (completedAtUtc - sentAtUtc).TotalMilliseconds
                    }));

                    var endToEndMs = (completedAtUtc - sentAtUtc).TotalMilliseconds;

                    if (!perfRuns.ContainsKey(testRun))
                    {
                        perfRuns[testRun] = new List<(bool Saved, double Ms)>();
                    }

                    var run = perfRuns[testRun];
                    run.Add((result == "Įvykis priimtas.", endToEndMs));

                    if (run.Count == 1000)
                    {
                        var saved = run.Count(item => item.Saved);
                        var onTime = run.Count(item => item.Saved && item.Ms <= 1000);
                        var slowest = run.Max(item => item.Ms);

                        Console.WriteLine($"PERF SUMMARY {testRun}: išsaugota {saved}/1000, per 1 s {onTime}/1000, lėčiausias {slowest:F0} ms");

                        perfRuns.Remove(testRun);
                    }
                }

                Console.WriteLine(result);

                channel.BasicAck(message.DeliveryTag, false);
            }
            catch (JsonException)
            {
                Console.WriteLine("Atmestas netinkamo formato pranešimas.");
                channel.BasicNack(message.DeliveryTag, false, false);
            }
            catch (Exception error)
            {
                Console.WriteLine($"Apdorojimo klaida: {error.Message}");
                channel.BasicNack(message.DeliveryTag, false, true);

                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}