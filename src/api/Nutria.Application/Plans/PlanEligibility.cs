using Nutria.Application.Profiles;

namespace Nutria.Application.Plans;

public static class PlanEligibility
{
    private const int MinimumAge = 18;
    private const decimal MinimumBmiToLoseWeight = 18.5m;

    public static PlanBlock? Check(BodyProfile body, bool hasConsent, DateOnly today)
    {
        if (body.AgeOn(today) < MinimumAge)
            return PlanBlock.Underage;

        if (body.Goal == Goal.LoseWeight && body.Bmi < MinimumBmiToLoseWeight)
            return PlanBlock.UnderweightLosingWeight;

        return hasConsent ? null : PlanBlock.MissingConsent;
    }
}
