using Nutria.Application.Commons.Exceptions;
using Nutria.Application.DayLogs;
using Nutria.Application.DayLogs.AddOffPlanMeal;
using Nutria.Application.DayLogs.ChangeItem;
using Nutria.Application.DayLogs.EditMeal;
using Nutria.Application.DayLogs.Exceptions;
using Nutria.Application.DayLogs.Open;
using Nutria.Application.DayLogs.Outputs;
using Nutria.Application.DayLogs.SwapItem;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Swaps;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.DayLogs;

public class DayCommandHandlerTests
{
    private static readonly DateOnly Today = TestPlans.Today;
    private static readonly DraftItem Balanced = new("balanced", "unit", 1.3m);

    [Fact]
    public async Task Opens_each_date_from_the_plan_that_was_valid_then()
    {
        var world = new World();
        var old = world.SaveActivePlan(Today.AddDays(-10));
        old.Close(Today.AddDays(-2));
        var current = world.SaveActivePlan(Today.AddDays(-2));

        await OpenAsync(world, Today.AddDays(-3));
        await OpenAsync(world, Today);

        Assert.Equal([old.Id, current.Id], world.Days.Saved.Values.OrderBy(day => day.Date).Select(day => day.PlanId));
    }

    [Fact]
    public async Task Opening_twice_returns_the_same_day()
    {
        var world = new World();
        world.SaveActivePlan(Today);

        var first = await OpenAsync(world, Today);
        var second = await OpenAsync(world, Today);

        Assert.Single(world.Days.Saved);
        Assert.Equal(first.Meals.Select(meal => meal.Id), second.Meals.Select(meal => meal.Id));
    }

    [Fact]
    public async Task Refuses_a_future_day_and_a_day_before_any_plan()
    {
        var world = new World();
        world.SaveActivePlan(Today);

        Assert.IsType<DayLogException>(await Record.ExceptionAsync(() => OpenAsync(world, Today.AddDays(1))));
        Assert.IsType<NotFoundException>(await Record.ExceptionAsync(() => OpenAsync(world, Today.AddDays(-1))));
    }

    [Fact]
    public async Task Changes_the_quantity_that_was_eaten()
    {
        var (world, day) = OpenDay();
        var rice = day.Meals[0].Items[0];

        await World.RunAsync(
            new ChangeItemCommandHandler(world.Sender, world.Days, world.Foods, world.Clock),
            new ChangeItemCommand(Today, rice.Id, Eaten: true, Quantity: 2, TestPlans.UserId));

        var changed = day.GetItem(rice.Id);
        Assert.Equal((64, 128), (day.GetEaten().Calories, changed.Planned!.Nutrition.Calories));
    }

    [Fact]
    public async Task Swaps_for_the_day_without_changing_the_plan()
    {
        var (world, day) = OpenDay();

        await SwapAsync(world, day, SwapScope.Day);

        Assert.Equal("balanced", day.Meals[0].Items[0].Portion.FoodCode);
        Assert.Equal("white-rice", Assert.Single(world.Plans.Saved).Value.GetMeals()[0].Items[0].Portion.FoodCode);
    }

    [Fact]
    public async Task Swaps_in_the_whole_plan_through_a_new_version()
    {
        var (world, day) = OpenDay();
        var old = world.Plans.Saved.Values.Single();

        await SwapAsync(world, day, SwapScope.Plan);

        var version = world.Plans.Saved.Values.Single(plan => plan.Status == PlanStatus.Active);
        Assert.Equal((PlanStatus.Closed, Today.AddDays(-1)), (old.Status, old.ValidUntil));
        Assert.Equal("balanced", version.GetMeals()[0].Items[0].Portion.FoodCode);
        Assert.Equal("white-rice", old.GetMeals()[0].Items[0].Portion.FoodCode);
        Assert.Equal((version.Id, "balanced"), (day.PlanId, day.Meals[0].Items[0].Portion.FoodCode));
    }

    [Fact]
    public async Task Swaps_in_the_whole_plan_only_from_today()
    {
        var (world, _) = OpenDay();
        var yesterday = world.SaveDay(world.Plans.Saved.Values.Single(), Today.AddDays(-1));

        var exception = await Record.ExceptionAsync(() => SwapAsync(world, yesterday, SwapScope.Plan));

        Assert.IsType<DayLogException>(exception);
        Assert.Single(world.Plans.Saved);
    }

    [Fact]
    public async Task Never_takes_an_amount_changed_for_one_day_into_the_plan()
    {
        var (world, day) = OpenDay();
        day.ReplacePortion(day.Meals[0].Items[0].Id, TestFoods.Rice.Serve("tablespoon", 12));
        var threeTimesThePlan = new DraftItem("balanced", "unit", 3.8m);

        var exception = await Record.ExceptionAsync(
            () => SwapAsync(world, day, SwapScope.Plan, threeTimesThePlan));

        Assert.IsType<DayLogException>(exception);
        Assert.False(DayOutput.Create(day, Today).Meals[0].Items[0].IsInPlan);
        Assert.Single(world.Plans.Saved);
    }

    [Fact]
    public async Task Refuses_a_swap_for_a_restricted_food()
    {
        var (world, day) = OpenDay();
        world.SaveProfile(World.Adult, TestPlans.Now.AddHours(1), Restriction.Gluten);

        var exception = await Record.ExceptionAsync(
            () => SwapAsync(world, day, SwapScope.Day, new DraftItem("dry-pasta", "handful", 0.5m)));

        Assert.IsType<SwapException>(exception);
    }

    [Fact]
    public async Task Editing_a_meal_changes_the_plan_from_today_on()
    {
        var (world, day) = OpenDay();

        await World.RunAsync(
            new EditDayMealCommandHandler(
                world.Sender, world.Days, new ActivePlanEditor(world.Plans, world.Clock), world.Clock),
            new EditDayMealCommand(Today, day.Meals[0].Id, "Late lunch", new TimeOnly(14, 0), TestPlans.UserId));

        var version = world.Plans.Saved.Values.Single(plan => plan.Status == PlanStatus.Active);
        Assert.Equal(("Late lunch", "Late lunch"), (day.Meals[0].Name, version.GetMeals()[0].Name));
    }

    [Fact]
    public async Task Logs_an_off_plan_meal_from_our_foods_even_when_restricted()
    {
        var (world, day) = OpenDay();
        world.SaveProfile(World.Adult, TestPlans.Now.AddHours(1), Restriction.Lactose);

        await AddOffPlanAsync(world, new DraftItem("plain-yogurt", "small pot", 1));

        Assert.Equal(87, day.GetEaten().Calories);
    }

    [Fact]
    public async Task Refuses_an_off_plan_food_outside_our_database()
    {
        var (world, _) = OpenDay();

        var exception = await Record.ExceptionAsync(() => AddOffPlanAsync(world, new DraftItem("pizza", "slice", 1)));

        Assert.IsType<NotFoundException>(exception);
    }

    private static (World World, DayLog Day) OpenDay()
    {
        var world = new World();

        return (world, world.SaveDay(world.SaveActivePlan(Today.AddDays(-5)), Today));
    }

    private static Task<DayOutput> OpenAsync(World world, DateOnly date) => World.RunAsync(
        new OpenDayCommandHandler(world.Sender, world.Days, world.Plans, world.Clock),
        new OpenDayCommand(date, TestPlans.UserId));

    private static Task<DayOutput> SwapAsync(
        World world, DayLog day, SwapScope scope, DraftItem? replacement = null) => World.RunAsync(
        new SwapDayItemCommandHandler(
            world.Sender, world.Days, world.Diet, new ActivePlanEditor(world.Plans, world.Clock), world.Clock),
        new SwapDayItemCommand(
            day.Date, day.Meals[0].Items[0].Id, replacement ?? Balanced, scope, TestPlans.UserId));

    private static Task<DayOutput> AddOffPlanAsync(World world, DraftItem item) => World.RunAsync(
        new AddOffPlanMealCommandHandler(world.Sender, world.Days, world.Foods, world.Clock),
        new AddOffPlanMealCommand(Today, "Snack", new TimeOnly(15, 0), [item], TestPlans.UserId));
}
