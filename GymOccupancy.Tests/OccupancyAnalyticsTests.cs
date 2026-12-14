using GymOccupancy.Models;
using GymOccupancy.Services;
using Xunit;

namespace GymOccupancy.Tests;

public class OccupancyAnalyticsTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 2, 10, 0, 0, TimeSpan.Zero);

    private static VisitEvent CreateEvent(string visitorId, string type, int minute)
    {
        return new VisitEvent
        {
            EventId = Guid.NewGuid(),
            CompanyId = "I001",
            ClubId = "K001",
            VisitorId = visitorId,
            Type = type,
            OccurredAt = Start.AddMinutes(minute)
        };
    }

    [Fact]
    public void Average_IsWeightedByTime()
    {
        var history = new List<VisitEvent>
        {
            CreateEvent("L001", "Entry", 0),    
            CreateEvent("L002", "Entry", 30),   
            CreateEvent("L001", "Exit", 60)     
        };

        var average = new OccupancyAnalytics().CalculateAverage(history, Start, Start.AddHours(1));

        Assert.Equal(1.5, average);
    }

    [Fact]
    public void NotEnoughHistory_ReturnsNoResult()
    {
        var history = new List<VisitEvent> { CreateEvent("L001", "Entry", 0) };

        var analytics = new OccupancyAnalytics();

        Assert.Null(analytics.CalculateAverage(history, Start, Start.AddHours(1)));
        Assert.Empty(analytics.CalculateWeeklyAverages(history, Start, Start.AddHours(1)));
    }

    [Fact]
    public void Hourly_UsesTimeWeightedAverage_AndKeepsPartialHour()
    {
        var history = new List<VisitEvent>
        {
            CreateEvent("L001", "Entry", 0),
            CreateEvent("L002", "Entry", 15),
            CreateEvent("L001", "Exit", 65)
        };

        var hours = new OccupancyAnalytics().CalculateHourly(history, Start, Start.AddHours(2));

        Assert.Equal(2, hours.Count);

        Assert.Equal(1.75, hours[0].AveragePeople, 3);
        Assert.Equal(60, hours[0].MinutesWithData, 3);

        Assert.Equal(2.0, hours[1].AveragePeople, 3);
        Assert.Equal(5, hours[1].MinutesWithData, 3);
    }

    [Fact]
    public void QuietestHour_IsLowestAmongHoursWithEnoughData()
    {
        var hours = new List<WeeklyOccupancy>
        {
            new() { Day = DayOfWeek.Monday, Hour = 10, AveragePeople = 5, MinutesWithData = 60 },
            new() { Day = DayOfWeek.Monday, Hour = 11, AveragePeople = 2, MinutesWithData = 120 },
            new() { Day = DayOfWeek.Tuesday, Hour = 3, AveragePeople = 0.5, MinutesWithData = 10 }
        };

        var quietest = new OccupancyAnalytics().FindQuietestHour(hours);

        Assert.NotNull(quietest);
        Assert.Equal(DayOfWeek.Monday, quietest.Day);
        Assert.Equal(11, quietest.Hour);
    }

    [Fact]
    public void QuietestHour_IsNull_WhenNoHourHasEnoughData()
    {
        var hours = new List<WeeklyOccupancy>
        {
            new() { Day = DayOfWeek.Monday, Hour = 10, AveragePeople = 1, MinutesWithData = 45 }
        };

        Assert.Null(new OccupancyAnalytics().FindQuietestHour(hours));
    }
}

