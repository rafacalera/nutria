using Nutria.Application.Commons.Exceptions;
using Nutria.Application.DayLogs;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Confirm;
using Nutria.Application.Plans.Outputs;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Plans;

public class ConfirmPlanCommandHandlerTests
{
    private static readonly DateOnly Today = TestPlans.Today;

    [Fact]
    public async Task Activates_the_proposal_and_closes_the_previous_plan()
    {
        var world = new World();
        var previous = world.SaveActivePlan(Today.AddDays(-5));
        var proposal = world.SaveProposal();

        await ConfirmAsync(world);

        Assert.Equal((PlanStatus.Closed, Today.AddDays(-1)), (previous.Status, previous.ValidUntil));
        Assert.Equal((PlanStatus.Active, Today), (proposal.Status, proposal.ValidFrom));
    }

    [Fact]
    public async Task Moves_the_open_day_to_the_new_plan_without_touching_past_days()
    {
        var world = new World();
        var previous = world.SaveActivePlan(Today.AddDays(-5));
        var yesterday = world.SaveDay(previous, Today.AddDays(-1));
        var today = world.SaveDay(previous, Today);
        today.SetMealStatus(today.Meals[0].Id, MealStatus.Done);
        var proposal = world.SaveProposal();

        await ConfirmAsync(world);

        Assert.Equal((previous.Id, proposal.Id), (yesterday.PlanId, today.PlanId));
        Assert.Equal([MealStatus.Done, MealStatus.Pending], today.Meals.Select(meal => meal.Status));
    }

    [Fact]
    public async Task Refuses_a_proposal_made_for_an_older_profile()
    {
        var world = new World();
        var proposal = world.SaveProposal();
        world.SaveProfile(World.Adult, TestPlans.Now.AddHours(1), Restriction.Meat);

        var exception = await Record.ExceptionAsync(() => ConfirmAsync(world));

        Assert.IsType<ConflictException>(exception);
        Assert.Equal(PlanStatus.Proposal, proposal.Status);
    }

    [Fact]
    public async Task Reports_a_missing_proposal()
    {
        Assert.IsType<NotFoundException>(await Record.ExceptionAsync(() => ConfirmAsync(new World())));
    }

    private static Task<PlanOutput> ConfirmAsync(World world) => World.RunAsync(
        new ConfirmPlanCommandHandler(world.Sender, world.Plans, world.Profiles, world.Days, world.Clock),
        new ConfirmPlanCommand(TestPlans.UserId));
}
