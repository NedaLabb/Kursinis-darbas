namespace GymOccupancy.Models;

public class Club
{
    public string ClubId { get; set; } = "";
    public string CompanyId { get; set; } = "";
    public string Name { get; set; } = "";
    public int CurrentPeopleCount { get; set; }
}