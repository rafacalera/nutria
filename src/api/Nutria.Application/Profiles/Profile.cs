using Nutria.Application.Commons.Aggregates;
using Nutria.Application.Profiles.Builders;
using Nutria.Application.Profiles.Events;
using Nutria.Application.Profiles.Exceptions;

namespace Nutria.Application.Profiles;

public class Profile : Entity
{
    private const decimal MinimumHeightCm = 50;
    private const decimal MaximumHeightCm = 300;
    private const decimal MinimumWeightKg = 20;
    private const decimal MaximumWeightKg = 500;
    private const int MaximumAge = 120;

    private Profile()
    {
    }

    public Profile(ProfileBuilder builder) : base(builder)
    {
        UserId = builder.UserId;
        Body = builder.Body;
        Restrictions = [.. builder.Restrictions.Distinct()];
        MealsPerDay = builder.MealsPerDay;

        Validate();

        RaiseEvent(new ProfileCreated(Id, UserId, CreatedAt));
    }

    public Guid UserId { get; private set; }
    public BodyProfile Body { get; private set; } = null!;
    public IReadOnlyList<Restriction> Restrictions { get; private set; } = [];
    public int MealsPerDay { get; private set; }

    private void Validate()
    {
        if (Body.HeightCm is < MinimumHeightCm or > MaximumHeightCm)
            throw new ProfileException($"Height must be between {MinimumHeightCm} and {MaximumHeightCm} cm.");

        if (Body.WeightKg is < MinimumWeightKg or > MaximumWeightKg)
            throw new ProfileException($"Weight must be between {MinimumWeightKg} and {MaximumWeightKg} kg.");

        var createdOn = DateOnly.FromDateTime(CreatedAt.UtcDateTime);
        if (Body.BirthDate > createdOn || Body.BirthDate < createdOn.AddYears(-MaximumAge))
            throw new ProfileException($"Birth date must be within the last {MaximumAge} years.");

        if (!MealSplit.Supports(MealsPerDay))
            throw new ProfileException("Meals per day must be between 2 and 6.");
    }
}
