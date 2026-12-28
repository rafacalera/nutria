using Nutria.Application.Profiles;
using Nutria.Application.Profiles.Builders;
using Nutria.Application.Profiles.Events;
using Nutria.Application.Profiles.Exceptions;

namespace Nutria.Tests.Units.Profiles;

public class ProfileTests
{
    private static readonly Guid UserId = Guid.Parse("8f0f6a4e-2f5b-4a59-9d0c-6c1b8f0d7a11");
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    private static readonly BodyProfile ValidBody = new(
        Sex.Female,
        BirthDate: new DateOnly(1992, 5, 10),
        HeightCm: 168,
        WeightKg: 74,
        Goal.LoseWeight,
        ActivityLevel.Light);

    [Fact]
    public void Keeps_the_data_it_was_created_with()
    {
        var profile = CreateProfile(ValidBody, mealsPerDay: 4, [Restriction.Lactose, Restriction.Eggs]);

        Assert.Equal(UserId, profile.UserId);
        Assert.Equal(ValidBody, profile.Body);
        Assert.Equal(4, profile.MealsPerDay);
        Assert.Equal([Restriction.Lactose, Restriction.Eggs], profile.Restrictions);
        Assert.Equal(Now, profile.CreatedAt);
    }

    [Fact]
    public void Announces_its_creation()
    {
        var profile = CreateProfile(ValidBody);

        Assert.Equal([new ProfileCreated(profile.Id, UserId, Now)], profile.GetEvents());
    }

    [Fact]
    public void Lists_each_restriction_once()
    {
        var profile = CreateProfile(ValidBody, restrictions: [Restriction.Meat, Restriction.Meat]);

        Assert.Equal([Restriction.Meat], profile.Restrictions);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(49.9)]
    [InlineData(300.1)]
    public void Rejects_an_implausible_height(double heightCm)
    {
        var body = ValidBody with { HeightCm = (decimal)heightCm };

        var exception = Record.Exception(() => CreateProfile(body));

        Assert.IsType<ProfileException>(exception);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(19.9)]
    [InlineData(500.1)]
    public void Rejects_an_implausible_weight(double weightKg)
    {
        var body = ValidBody with { WeightKg = (decimal)weightKg };

        var exception = Record.Exception(() => CreateProfile(body));

        Assert.IsType<ProfileException>(exception);
    }

    [Theory]
    [InlineData("2026-12-29")]
    [InlineData("1906-12-27")]
    public void Rejects_an_implausible_birth_date(string birthDate)
    {
        var body = ValidBody with { BirthDate = DateOnly.Parse(birthDate) };

        var exception = Record.Exception(() => CreateProfile(body));

        Assert.IsType<ProfileException>(exception);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void Rejects_a_number_of_meals_outside_2_to_6(int mealsPerDay)
    {
        var exception = Record.Exception(() => CreateProfile(ValidBody, mealsPerDay));

        Assert.IsType<ProfileException>(exception);
    }

    private static Profile CreateProfile(
        BodyProfile body, int mealsPerDay = 4, IReadOnlyList<Restriction>? restrictions = null) =>
        new(ProfileBuilder
            .Create(body)
            .SetMealsPerDay(mealsPerDay)
            .SetRestrictions(restrictions ?? [])
            .SetUserId(UserId)
            .SetTimestamp(Now));
}
