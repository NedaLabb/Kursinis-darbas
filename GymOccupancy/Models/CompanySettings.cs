namespace GymOccupancy.Models;

public class CompanySettings
{
    public const int DefaultCrowdedAt = 30;

    public string CompanyId { get; set; } = "";
    public int CrowdedAt { get; set; } = DefaultCrowdedAt;
}