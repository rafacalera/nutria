using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Events;
using Nutria.Application.Plans.Exceptions;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Outputs;
using Nutria.Application.Profiles;
using Nutria.Application.Profiles.Exceptions;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Plans;

public class GeneratePlanCommandHandlerTests
{
    [Fact]
    public async Task Saves_a_proposal_with_calculated_targets_and_its_source()
    {
        var world = new World();

        var output = await GenerateAsync(world);

        var plan = Assert.Single(world.Plans.Saved).Value;
        Assert.Equal((plan.Id, PlanStatus.Proposal), (output.Id, plan.Status));
        Assert.Equal((1600, world.Profile.Id), (plan.Targets.Calories, plan.ProfileId));
        Assert.Equal(("Fake", "fake-model", "v1"), (plan.Source.Provider, plan.Source.Model, plan.Source.Prompt));
        Assert.InRange(output.Total.Calories, 1520, 1680);
        Assert.IsType<PlanProposed>(Assert.Single(world.Sender.Published));
    }

    [Fact]
    public async Task Offers_the_ai_only_the_foods_that_fit_the_restrictions()
    {
        var world = new World(restrictions: [Restriction.Lactose, Restriction.Gluten]);

        await GenerateAsync(world);

        var codes = world.Ai.DayRequests.Single().Foods.Select(food => food.Code).ToList();
        Assert.Contains("white-rice", codes);
        Assert.DoesNotContain("plain-yogurt", codes);
        Assert.DoesNotContain("dry-pasta", codes);
    }

    [Fact]
    public async Task Refuses_a_restricted_food_even_when_the_ai_insists()
    {
        var world = new World(restrictions: Restriction.Meat);

        var exception = await Record.ExceptionAsync(() => GenerateAsync(world));

        Assert.IsType<UnavailableException>(exception);
        Assert.Empty(world.Plans.Saved);
    }

    [Fact]
    public async Task Retries_with_the_problems_of_the_previous_draft()
    {
        var world = new World();
        world.Ai.Days.InsertRange(0, [_ => null, request => [.. TestDrafts.OnTarget(request).Skip(1)]]);

        await GenerateAsync(world);

        Assert.Equal(3, world.Ai.DayRequests.Count);
        Assert.Null(world.Ai.DayRequests[1].PreviousAttempt);
        Assert.Contains("Breakfast is missing or empty.", world.Ai.DayRequests[2].PreviousAttempt!.Problems);
        Assert.Single(world.Plans.Saved);
    }

    [Fact]
    public async Task Gives_up_after_three_attempts_and_leaves_the_active_plan_alone()
    {
        var world = new World();
        var active = world.SaveActivePlan(TestPlans.Today);
        world.Ai.Days.Clear();
        world.Ai.Days.Add(_ => null);

        var exception = await Record.ExceptionAsync(() => GenerateAsync(world));

        Assert.IsType<UnavailableException>(exception);
        Assert.Equal(3, world.Ai.DayRequests.Count);
        Assert.Equal(PlanStatus.Active, Assert.Single(world.Plans.Saved).Value.Status);
        Assert.Equal(active.Id, world.Plans.Saved.Keys.Single());
    }

    [Fact]
    public async Task Saves_nothing_when_the_user_deletes_the_data_while_the_ai_works()
    {
        var world = new World();
        world.Ai.WhileWorking = world.Profiles.Saved.Clear;

        var exception = await Record.ExceptionAsync(() => GenerateAsync(world));

        Assert.IsType<ConflictException>(exception);
        Assert.Empty(world.Plans.Saved);
    }

    [Fact]
    public async Task Replaces_the_previous_proposal()
    {
        var world = new World();
        var previous = world.SaveProposal();

        var output = await GenerateAsync(world);

        Assert.Equal((PlanStatus.Closed, null), (previous.Status, previous.ValidUntil));
        Assert.Equal(PlanStatus.Proposal, world.Plans.Saved[output.Id].Status);
    }

    [Fact]
    public async Task Never_calls_the_ai_when_the_plan_is_blocked()
    {
        var world = new World(World.Adult with { BirthDate = new DateOnly(2009, 1, 1) });

        var exception = await Record.ExceptionAsync(() => GenerateAsync(world));

        Assert.IsType<PlanBlockedException>(exception);
        Assert.Empty(world.Ai.DayRequests);
    }

    [Fact]
    public async Task Tells_the_ai_the_minimum_calories_for_the_sex()
    {
        var world = new World(World.Adult with { Sex = Sex.Male });

        await GenerateAsync(world);

        Assert.Equal(1500, world.Ai.DayRequests[0].MinimumCalories);
    }

    [Fact]
    public async Task Requires_consent()
    {
        var world = new World();
        world.User.RevokeConsent(TestPlans.Now);

        var exception = await Record.ExceptionAsync(() => GenerateAsync(world));

        Assert.IsType<ProfileRequiredException>(exception);
        Assert.Empty(world.Ai.DayRequests);
    }

    private static Task<PlanOutput> GenerateAsync(World world) => World.RunAsync(
        new GeneratePlanCommandHandler(world.Sender, world.Diet, world.Plans, world.Ai, world.Clock),
        new GeneratePlanCommand(TestPlans.UserId));
}
