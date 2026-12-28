using Nutria.Application.Plans;
using Nutria.Application.Profiles;

namespace Nutria.Tests.Units.Plans;

public class PlanEligibilityTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    private static readonly BodyProfile HealthyAdult = new(
        Sex.Female,
        BirthDate: new DateOnly(1992, 5, 10),
        HeightCm: 168,
        WeightKg: 74,
        Goal.LoseWeight,
        ActivityLevel.Light);

    [Fact]
    public void Allows_a_healthy_adult_who_gave_consent()
    {
        Assert.Null(PlanEligibility.Check(HealthyAdult, hasConsent: true, Today));
    }

    [Fact]
    public void Blocks_someone_who_turns_18_tomorrow()
    {
        var minor = HealthyAdult with { BirthDate = new DateOnly(2008, 12, 29) };

        Assert.Equal(PlanBlock.Underage, PlanEligibility.Check(minor, hasConsent: true, Today));
    }

    [Fact]
    public void Allows_someone_who_turns_18_today()
    {
        var newAdult = HealthyAdult with { BirthDate = new DateOnly(2008, 12, 28) };

        Assert.Null(PlanEligibility.Check(newAdult, hasConsent: true, Today));
    }

    [Fact]
    public void Blocks_weight_loss_when_bmi_is_below_18_5()
    {
        var underweight = HealthyAdult with { HeightCm = 200, WeightKg = 73.9m };

        Assert.Equal(
            PlanBlock.UnderweightLosingWeight,
            PlanEligibility.Check(underweight, hasConsent: true, Today));
    }

    [Fact]
    public void Allows_weight_loss_when_bmi_is_exactly_18_5()
    {
        var atTheLimit = HealthyAdult with { HeightCm = 200, WeightKg = 74 };

        Assert.Null(PlanEligibility.Check(atTheLimit, hasConsent: true, Today));
    }

    [Theory]
    [InlineData(Goal.MaintainWeight)]
    [InlineData(Goal.GainMuscle)]
    [InlineData(Goal.EatBetter)]
    public void Allows_other_goals_when_underweight(Goal goal)
    {
        var underweight = HealthyAdult with { HeightCm = 200, WeightKg = 60, Goal = goal };

        Assert.Null(PlanEligibility.Check(underweight, hasConsent: true, Today));
    }

    [Fact]
    public void Blocks_when_consent_is_missing()
    {
        Assert.Equal(
            PlanBlock.MissingConsent,
            PlanEligibility.Check(HealthyAdult, hasConsent: false, Today));
    }
}
