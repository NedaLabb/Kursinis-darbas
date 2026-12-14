using GymOccupancy.Models;

namespace GymOccupancy.Services;


public class CrowdingPolicy
{
    public bool IsCrowded(int peopleCount, CompanySettings? settings)
    {
        var crowdedAt = settings?.CrowdedAt ?? CompanySettings.DefaultCrowdedAt;

        return peopleCount >= crowdedAt;
    }
}