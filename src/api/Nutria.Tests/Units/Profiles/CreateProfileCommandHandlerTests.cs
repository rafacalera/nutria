using Nutria.Application.Plans;
using Nutria.Application.Profiles;
using Nutria.Application.Profiles.Create;
using Nutria.Application.Profiles.Events;
using Nutria.Application.Profiles.Exceptions;
using Nutria.Application.Profiles.Outputs;
using Nutria.Application.Users;
using Nutria.Application.Users.Builders;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Profiles;

public class CreateProfileCommandHandlerTests
{
    private static readonly Guid UserId = Guid.Parse("8f0f6a4e-2f5b-4a59-9d0c-6c1b8f0d7a11");
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly CreateProfileCommand Command = new(
        new BodyProfile(
            Sex.Female, new DateOnly(1992, 5, 10), HeightCm: 168, WeightKg: 74, Goal.LoseWeight, ActivityLevel.Light),
        [Restriction.Lactose],
        MealsPerDay: 4,
        UserId);

    private readonly RecordingSender _sender = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryProfileRepository _profiles = new();

    [Fact]
    public async Task Saves_the_profile_and_returns_its_targets()
    {
        GivenUser(withConsent: true);

        var output = await HandleAsync(Command);

        var profile = Assert.Single(_profiles.Saved).Value;
        Assert.Equal(Command.Body, profile.Body);
        Assert.Equal(profile.Id, output.Id);
        Assert.Equal(1600, output.Targets.Calories);
        Assert.Null(output.PlanBlock);
        Assert.Equal([new ProfileCreated(profile.Id, UserId, Now)], _sender.Published);
    }

    [Fact]
    public async Task Saves_a_minor_but_reports_that_plans_are_blocked()
    {
        GivenUser(withConsent: true);
        var minor = Command with { Body = Command.Body with { BirthDate = new DateOnly(2010, 1, 1) } };

        var output = await HandleAsync(minor);

        Assert.Single(_profiles.Saved);
        Assert.Equal(PlanBlock.Underage, output.PlanBlock);
    }

    [Fact]
    public async Task Saves_nothing_when_the_user_is_unknown()
    {
        var exception = await Record.ExceptionAsync(() => HandleAsync(Command));

        AssertNothingWasSaved(exception);
    }

    [Fact]
    public async Task Saves_nothing_without_consent()
    {
        GivenUser(withConsent: false);

        var exception = await Record.ExceptionAsync(() => HandleAsync(Command));

        AssertNothingWasSaved(exception);
    }

    private void AssertNothingWasSaved(Exception? exception)
    {
        Assert.IsType<CreateProfileHandlerException>(exception);
        Assert.Empty(_profiles.Saved);
        Assert.Empty(_sender.Published);
    }

    private void GivenUser(bool withConsent)
    {
        var user = new User(
            UserBuilder.Create().SetUserId(UserId).SetName("Ana").SetEmail("ana@example.com").SetTimestamp(Now));

        if (withConsent)
            user.AcceptConsent(Consent.CurrentTextVersion, Now);

        _users.Saved[UserId] = user;
    }

    private Task<ProfileOutput> HandleAsync(CreateProfileCommand command) =>
        new CreateProfileCommandHandler(_sender, _profiles, _users, new FixedTimeProvider(Now))
            .HandleAsync(command, TestContext.Current.CancellationToken);
}
