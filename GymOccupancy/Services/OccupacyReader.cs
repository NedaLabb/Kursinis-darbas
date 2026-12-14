using GymOccupancy.Data;
using Microsoft.EntityFrameworkCore;
using GymOccupancy.Models;

namespace GymOccupancy.Services;

public class OccupancyReader
{
    private readonly GymDbContext db;

    public OccupancyReader(GymDbContext db)
    {
        this.db = db;
    }

    public async Task<int?> GetCurrentCountAsync(string clubId)
    {
        return await db.Clubs
            .Where(club => club.ClubId == clubId)
            .Select(club => (int?)club.CurrentPeopleCount)
            .SingleOrDefaultAsync();
    }

    public async Task<List<VisitEvent>> GetHistoryAsync(string clubId)
    {
        var history = await db.VisitEvents.Where(visit => visit.ClubId == clubId) .OrderBy(visit => visit.OccurredAt).ToListAsync();
        return history;
    }
}