using Nutria.Application.Commons.Builders;

namespace Nutria.Application.Profiles.Builders;

public class ProfileBuilder : EntityBuilder
{
    public required BodyProfile Body { get; init; }
    public IReadOnlyList<Restriction> Restrictions { get; private set; } = [];
    public int MealsPerDay { get; private set; }

    public static ProfileBuilder Create(BodyProfile body) => new() { Body = body };

    public ProfileBuilder SetRestrictions(IReadOnlyList<Restriction> restrictions)
    {
        Restrictions = restrictions;
        return this;
    }

    public ProfileBuilder SetMealsPerDay(int mealsPerDay)
    {
        MealsPerDay = mealsPerDay;
        return this;
    }

    public ProfileBuilder SetUserId(Guid userId)
    {
        UserId = userId;
        return this;
    }

    public ProfileBuilder SetTimestamp(DateTimeOffset timestamp)
    {
        Timestamp = timestamp;
        return this;
    }
}
