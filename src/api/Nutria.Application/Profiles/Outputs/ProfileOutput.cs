using Nutria.Application.Plans;

namespace Nutria.Application.Profiles.Outputs;

public record ProfileOutput(
    Guid Id,
    BodyProfile Body,
    IReadOnlyList<Restriction> Restrictions,
    int MealsPerDay,
    DateTimeOffset CreatedAt,
    Targets Targets,
    PlanBlock? PlanBlock)
{
    public static ProfileOutput Create(Profile profile, bool hasConsent, DateOnly today) => new(
        profile.Id,
        profile.Body,
        profile.Restrictions,
        profile.MealsPerDay,
        profile.CreatedAt,
        Targets.Calculate(profile.Body, profile.MealsPerDay, today),
        PlanEligibility.Check(profile.Body, hasConsent, today));
}
