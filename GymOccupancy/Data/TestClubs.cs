using GymOccupancy.Models;
using Microsoft.EntityFrameworkCore;

namespace GymOccupancy.Data;

public static class TestClubs
{
    public static async Task CreateAsync(GymDbContext db)
    {
        if (await db.Clubs.AnyAsync())
        {
            return;
        }

        db.Clubs.AddRange(
            new Club { ClubId = "K001", CompanyId = "I001", Name = "Centro klubas" },
            new Club { ClubId = "K002", CompanyId = "I001", Name = "Parko klubas" },
            new Club { ClubId = "K003", CompanyId = "I002", Name = "Šiaurės klubas" });

        await db.SaveChangesAsync();
    }
}