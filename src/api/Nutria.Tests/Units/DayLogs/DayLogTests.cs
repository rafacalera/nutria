using Nutria.Application.Commons.Exceptions;
using Nutria.Application.DayLogs;
using Nutria.Application.DayLogs.Builders;
using Nutria.Application.DayLogs.Exceptions;
using Nutria.Application.Foods;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Exceptions;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.DayLogs;

public class DayLogTests
{
    private static readonly FoodPortion Rice = TestFoods.Rice.Serve("tablespoon", 4);
    private static readonly FoodPortion Chicken = TestFoods.Chicken.Serve("medium fillet", 1);
    private static readonly FoodPortion Yogurt = TestFoods.Yogurt.Serve("small pot", 1);

    [Fact]
    public void Opens_as_a_pending_copy_of_the_plan()
    {
        var plan = TestPlans.ActiveSince(TestPlans.Today);

        var day = Open(plan);

        Assert.Equal((plan.Id, plan.UserId, TestPlans.Today), (day.PlanId, day.UserId, day.Date));
        Assert.Equal(plan.Targets, day.Targets);
        Assert.All(day.Meals, meal => Assert.Equal((MealStatus.Pending, MealOrigin.Plan), (meal.Status, meal.Origin)));
        Assert.Equal([Rice, Chicken, Yogurt], day.Meals.SelectMany(meal => meal.Items).Select(item => item.Portion));
        Assert.Equal(Nutrition.Zero, day.GetEaten());
    }

    [Fact]
    public void Marking_a_meal_done_eats_every_item()
    {
        var day = Open();

        day.SetMealStatus(Lunch(day).Id, MealStatus.Done);

        Assert.Equal(MealStatus.Done, Lunch(day).Status);
        Assert.Equal(Rice.Nutrition.Calories + Chicken.Nutrition.Calories, day.GetEaten().Calories);
    }

    [Theory]
    [InlineData(MealStatus.Pending)]
    [InlineData(MealStatus.Skipped)]
    public void Leaving_done_uneats_every_item(MealStatus status)
    {
        var day = Open();
        day.SetMealStatus(Lunch(day).Id, MealStatus.Done);

        day.SetMealStatus(Lunch(day).Id, status);

        Assert.Equal(status, Lunch(day).Status);
        Assert.Equal(0, day.GetEaten().Calories);
    }

    [Fact]
    public void A_done_meal_stays_done_while_something_was_eaten()
    {
        var day = Open();
        day.SetMealStatus(Lunch(day).Id, MealStatus.Done);

        day.SetItemEaten(Lunch(day).Items[0].Id, eaten: false);
        var afterFirst = Lunch(day).Status;
        day.SetItemEaten(Lunch(day).Items[1].Id, eaten: false);

        Assert.Equal((MealStatus.Done, MealStatus.Pending), (afterFirst, Lunch(day).Status));
    }

    [Fact]
    public void A_pending_meal_is_done_once_every_item_was_eaten()
    {
        var day = Open();

        day.SetItemEaten(Lunch(day).Items[0].Id, eaten: true);
        var afterFirst = Lunch(day).Status;
        day.SetItemEaten(Lunch(day).Items[1].Id, eaten: true);

        Assert.Equal((MealStatus.Pending, MealStatus.Done), (afterFirst, Lunch(day).Status));
    }

    [Fact]
    public void Replacing_a_portion_keeps_what_was_planned()
    {
        var day = Open();
        var item = Lunch(day).Items[0];

        day.ReplacePortion(item.Id, Yogurt);

        Assert.Equal((Rice, Yogurt), (Lunch(day).Items[0].Planned, Lunch(day).Items[0].Portion));
    }

    [Fact]
    public void A_swap_in_the_whole_plan_changes_what_was_planned_too()
    {
        var plan = TestPlans.ActiveSince(TestPlans.Today.AddDays(-3));
        var day = Open(plan);
        var item = Lunch(day).Items[0];
        var version = plan.GetVersionToEdit(TestPlans.Today, TestPlans.Now);

        day.ReplacePlannedPortion(item.Id, Yogurt);
        day.UseVersion(version);

        Assert.Equal((Yogurt, Yogurt), (Lunch(day).Items[0].Planned, Lunch(day).Items[0].Portion));
        Assert.Equal(version.Id, day.PlanId);
    }

    [Fact]
    public void Adds_an_off_plan_meal_already_eaten_in_time_order()
    {
        var day = Open();

        day.AddOffPlanMeal("Office cake", new TimeOnly(15, 0), [Yogurt]);

        Assert.Equal(["Lunch", "Office cake", "Dinner"], day.Meals.Select(meal => meal.Name));
        Assert.Equal((MealStatus.Done, MealOrigin.OffPlan), (day.Meals[1].Status, day.Meals[1].Origin));
        Assert.Equal(Yogurt.Nutrition, day.GetEaten());
    }

    [Fact]
    public void An_off_plan_meal_needs_items_and_may_share_a_time()
    {
        var day = Open();

        Assert.IsType<DayLogException>(Record.Exception(() => day.AddOffPlanMeal("Snack", new TimeOnly(15, 0), [])));
        Assert.Null(Record.Exception(() => day.AddOffPlanMeal("Snack", new TimeOnly(12, 30), [Rice])));
    }

    [Fact]
    public void Removes_only_off_plan_meals()
    {
        var day = Open();
        day.AddOffPlanMeal("Snack", new TimeOnly(15, 0), [Rice]);

        day.RemoveOffPlanMeal(day.Meals[1].Id);

        Assert.Equal(["Lunch", "Dinner"], day.Meals.Select(meal => meal.Name));
        Assert.IsType<DayLogException>(Record.Exception(() => day.RemoveOffPlanMeal(Lunch(day).Id)));
    }

    [Fact]
    public void Adds_and_undoes_water()
    {
        var day = Open();

        day.AddWater(200, TestPlans.Now);
        day.AddWater(300, TestPlans.Now);
        day.UndoWater();

        Assert.Equal(200, day.GetWaterMl());
    }

    [Fact]
    public void Undoing_without_water_does_nothing()
    {
        var day = Open();

        day.UndoWater();

        Assert.Equal(0, day.GetWaterMl());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-200)]
    [InlineData(2001)]
    public void Rejects_an_invalid_amount_of_water(int ml)
    {
        Assert.IsType<DayLogException>(Record.Exception(() => Open().AddWater(ml, TestPlans.Now)));
    }

    [Fact]
    public void Edits_a_meal_with_the_same_rules_as_the_plan()
    {
        var day = Open();

        day.EditMeal(Lunch(day).Id, "Late lunch", new TimeOnly(14, 0));

        Assert.Equal(("Late lunch", new TimeOnly(14, 0)), (day.Meals[0].Name, day.Meals[0].Time));
        Assert.IsType<PlanException>(
            Record.Exception(() => day.EditMeal(day.Meals[0].Id, "Late lunch", new TimeOnly(19, 30))));
    }

    [Fact]
    public void Following_a_new_plan_keeps_what_was_already_logged()
    {
        var day = Open();
        day.SetMealStatus(Lunch(day).Id, MealStatus.Done);
        day.AddOffPlanMeal("Snack", new TimeOnly(15, 0), [Rice]);
        day.AddWater(200, TestPlans.Now);
        var next = TestPlans.ActiveSince(TestPlans.Today);

        day.FollowPlan(next);

        Assert.Equal(next.Id, day.PlanId);
        Assert.Equal(["Lunch", "Snack", "Dinner"], day.Meals.Select(meal => meal.Name));
        Assert.Equal(next.GetMeals()[1].Id, day.Meals[2].PlanMealId);
        Assert.Null(day.Meals[0].PlanMealId);
        Assert.All(day.Meals[0].Items, item => Assert.Null(item.PlanItemId));
        Assert.Equal(200, day.GetWaterMl());
    }

    [Fact]
    public void Following_a_new_plan_keeps_an_off_plan_meal_with_no_item_marked_as_eaten()
    {
        var day = Open();
        day.AddOffPlanMeal("Snack", new TimeOnly(15, 0), [Rice]);
        day.SetItemEaten(day.Meals.Single(meal => meal.Name == "Snack").Items[0].Id, false);

        day.FollowPlan(TestPlans.ActiveSince(TestPlans.Today));

        Assert.Contains(day.Meals, meal => meal.Name == "Snack");
    }

    [Fact]
    public void Reports_an_unknown_meal_or_item()
    {
        var day = Open();

        Assert.IsType<NotFoundException>(
            Record.Exception(() => day.SetMealStatus(Guid.NewGuid(), MealStatus.Done)));
        Assert.IsType<NotFoundException>(Record.Exception(() => day.SetItemEaten(Guid.NewGuid(), true)));
    }

    private static DayLog Open(Plan? plan = null) => new(
        DayLogBuilder.Create(plan ?? TestPlans.ActiveSince(TestPlans.Today), TestPlans.Today, TestPlans.Now));

    private static MealLog Lunch(DayLog day) => day.Meals[0];
}
