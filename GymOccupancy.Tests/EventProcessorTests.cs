using GymOccupancy.Data;
using GymOccupancy.Models;
using GymOccupancy.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GymOccupancy.Tests;

public class EventProcessorTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly GymDbContext db;
    private readonly EventProcessor processor;

    public EventProcessorTests()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<GymDbContext>().UseSqlite(connection).Options;

        db = new GymDbContext(options);
        db.Database.EnsureCreated();

        db.Clubs.AddRange(
            new Club { ClubId = "K001", CompanyId = "I001", Name = "Centro klubas" },
            new Club { ClubId = "K003", CompanyId = "I002", Name = "Šiaurės klubas" });
        db.SaveChanges();

        processor = new EventProcessor(db);
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }

    private static VisitEvent CreateEvent(string companyId, string clubId, string visitorId, string type, int minute)
    {
        return new VisitEvent
        {
            EventId = Guid.NewGuid(),
            CompanyId = companyId,
            ClubId = clubId,
            VisitorId = visitorId,
            Type = type,
            OccurredAt = new DateTimeOffset(2026, 10, 2, 10, 0, 0, TimeSpan.Zero).AddMinutes(minute)
        };
    }

    private int GetCount(string clubId)
    {
        return db.Clubs.AsNoTracking().Single(club => club.ClubId == clubId).CurrentPeopleCount;
    }

    [Fact]
    public async Task TwoEntriesAndOneExit_LeaveOneVisitor()
    {
        Assert.Equal("Įvykis priimtas.", await processor.ProcessAsync("I001", CreateEvent("I001", "K001", "L001", "Entry", 0)));
        Assert.Equal("Įvykis priimtas.", await processor.ProcessAsync("I001", CreateEvent("I001", "K001", "L002", "Entry", 15)));
        Assert.Equal(2, GetCount("K001"));

        Assert.Equal("Įvykis priimtas.", await processor.ProcessAsync("I001", CreateEvent("I001", "K001", "L001", "Exit", 65)));
        Assert.Equal(1, GetCount("K001"));
    }

    [Fact]
    public async Task SameEventTwice_IsCountedOnce()
    {
        var entry = CreateEvent("I001", "K001", "L001", "Entry", 0);

        Assert.Equal("Įvykis priimtas.", await processor.ProcessAsync("I001", entry));
        Assert.Equal("Šis įvykis jau yra apdorotas.", await processor.ProcessAsync("I001", entry));

        Assert.Equal(1, GetCount("K001"));
        Assert.Equal(1, db.VisitEvents.Count());
    }

    [Fact]
    public async Task ExitWithoutEntry_IsRejected()
    {
        var result = await processor.ProcessAsync("I001", CreateEvent("I001", "K001", "L003", "Exit", 0));

        Assert.Equal("Negalima užregistruoti išėjimo: lankytojo nėra klube.", result);
        Assert.Equal(0, GetCount("K001"));
        Assert.Empty(db.VisitEvents);
    }

    [Fact]
    public async Task OtherCompanyClub_CannotBeChanged()
    {
        Assert.Equal("Įvykis priimtas.", await processor.ProcessAsync("I002", CreateEvent("I002", "K003", "L001", "Entry", 0)));

        // I001 bando įleisti lankytoją į I002 klubą K003
        var result = await processor.ProcessAsync("I001", CreateEvent("I001", "K003", "L002", "Entry", 5));

        Assert.Equal("Klubas nerastas arba nepriklauso šiai įmonei.", result);
        Assert.Equal(1, GetCount("K003"));
        Assert.Single(db.VisitEvents);
    }
}