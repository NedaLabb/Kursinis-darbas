using System.Data;
using GymOccupancy.Data;
using GymOccupancy.Models;
using Microsoft.EntityFrameworkCore;

namespace GymOccupancy.Services;

public class EventProcessor
{
    private readonly GymDbContext db;

    public EventProcessor(GymDbContext db)
    {
        this.db = db;
    }

    public async Task<string> ProcessAsync(string companyId, VisitEvent visitEvent){
        using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        if (visitEvent.EventId == Guid.Empty || string.IsNullOrWhiteSpace(visitEvent.VisitorId) || visitEvent.OccurredAt == default || visitEvent.CompanyId != companyId)
        {
            return "Netinkami įvykio duomenys.";
        }

        var club = await db.Clubs.SingleOrDefaultAsync(c => c.ClubId == visitEvent.ClubId && c.CompanyId == companyId);

        if (club is null)
        {
            return "Klubas nerastas arba nepriklauso šiai įmonei.";
        }

        if (await db.VisitEvents.AnyAsync(v => v.EventId == visitEvent.EventId))
        {
            return "Šis įvykis jau yra apdorotas.";
        }

        var visitor = await db.ClubVisitors.FindAsync(club.ClubId, visitEvent.VisitorId);

        if (visitEvent.Type == "Entry")
        {
            if (visitor is not null)
                return "Lankytojas jau yra klube.";

            db.ClubVisitors.Add(new ClubVisitor
            {
                ClubId = club.ClubId,
                VisitorId = visitEvent.VisitorId
            });

            club.CurrentPeopleCount++;
        }
        else if (visitEvent.Type == "Exit")
        {
            if (visitor is null)
                return "Negalima užregistruoti išėjimo: lankytojo nėra klube.";

            db.ClubVisitors.Remove(visitor);
            club.CurrentPeopleCount--;
        }
        else
        {
            return "Nežinomas įvykio tipas.";
        }

        db.VisitEvents.Add(visitEvent);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return "Įvykis priimtas.";
    }
}