using Nutria.Application.Commons;
using Nutria.Application.Commons.Builders;
using Nutria.Application.Profiles;

namespace Nutria.Application.Plans.Builders;

public class PlanBuilder : EntityBuilder
{
    public Guid ProfileId { get; private set; }
    public required Targets Targets { get; init; }
    public required IReadOnlyList<PlanMeal> Meals { get; init; }
    public required AiSource Source { get; init; }

    public static PlanBuilder Create(Targets targets, IReadOnlyList<PlanMeal> meals, AiSource source) =>
        new() { Targets = targets, Meals = meals, Source = source };

    public PlanBuilder SetProfileId(Guid profileId)
    {
        ProfileId = profileId;
        return this;
    }

    public PlanBuilder SetUserId(Guid userId)
    {
        UserId = userId;
        return this;
    }

    public PlanBuilder SetTimestamp(DateTimeOffset timestamp)
    {
        Timestamp = timestamp;
        return this;
    }
}
