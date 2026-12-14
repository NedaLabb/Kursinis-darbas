using System.Diagnostics;

namespace ScannerSimulator;
public class PerformanceScenario{
    private static List<VisitEvent> CreateEvents(Guid runId)
    {
        var events = new List<VisitEvent>(1000);

        for (int i = 0; i < 500; i++)
        {
            bool isEntry = i < 300;
            int visitorNumber;

            if (isEntry)
            {
                visitorNumber = i;
            }
            else
            {
                visitorNumber = i - 300;
            }

            events.Add(CreateEvent("I001", "K002"));
            events.Add(CreateEvent("I002", "K003"));

            VisitEvent CreateEvent(string companyId, string clubId) => new()
            {
                EventId = Guid.NewGuid(),
                RunId = runId,
                CompanyId = companyId,
                ClubId = clubId,
                VisitorId = $"{runId:N}-{visitorNumber}",
                Type = isEntry ? "Entry" : "Exit"
            };
        }

        return events;
    }

    public async Task RunAsync(EventSender sender)
    {
        var runId = Guid.NewGuid();
        var events = CreateEvents(runId);

        Console.WriteLine($"Bandymo ID: {runId}");
        var timer = Stopwatch.StartNew();

        for (int i = 0; i < events.Count; i++)
        {
            var sendAt = TimeSpan.FromMilliseconds(i * 10);
            var remaining = sendAt - timer.Elapsed;

            if (remaining > TimeSpan.Zero)
            {
                await Task.Delay(remaining);
            }

            var visitEvent = events[i];
            var now = DateTimeOffset.UtcNow;
            visitEvent.OccurredAt = now;
            visitEvent.SentAtUtc = now;

            sender.Send(visitEvent);
        }

        timer.Stop();
        Console.WriteLine($"Išsiųsta: {events.Count} įvykių.");
        Console.WriteLine($"Siuntimo trukmė: {timer.Elapsed.TotalSeconds:F3} s.");
    }
}