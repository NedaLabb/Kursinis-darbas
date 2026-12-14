using GymOccupancy.Models;
using GymOccupancy.Services;
using Xunit;

namespace GymOccupancy.Tests;

public class CrowdingPolicyTests
{
    [Fact]
    public void SameCount_DifferentCompanySettings_GiveDifferentResults()
    {
        var policy = new CrowdingPolicy();
        var company1 = new CompanySettings { CompanyId = "I001", CrowdedAt = 20 };
        var company2 = new CompanySettings { CompanyId = "I002", CrowdedAt = 150 };

        Assert.True(policy.IsCrowded(100, company1));
        Assert.False(policy.IsCrowded(100, company2));
    }

    [Fact]
    public void WithoutSettings_DefaultLimitIsUsed()
    {
        var policy = new CrowdingPolicy();

        Assert.False(policy.IsCrowded(CompanySettings.DefaultCrowdedAt - 1, null));
        Assert.True(policy.IsCrowded(CompanySettings.DefaultCrowdedAt, null));
    }
}