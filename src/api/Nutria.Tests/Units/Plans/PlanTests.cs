using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Exceptions;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Plans;

public class PlanTests
{
    private static readonly DateOnly Today = TestPlans.Today;

    [Fact]
    public void Starts_as_a_daily_proposal_without_dates()
    {
        var plan = TestPlans.Proposal();

        Assert.Equal((PlanType.Daily, PlanStatus.Proposal), (plan.Type, plan.Status));
        Assert.Null(plan.ValidFrom);
        Assert.Equal(["Lunch", "Dinner"], plan.GetMeals().Select(meal => meal.Name));
    }

    [Fact]
    public void Becomes_valid_when_activated()
    {
        var plan = TestPlans.ActiveSince(Today);

        Assert.Equal((PlanStatus.Active, Today, null), (plan.Status, plan.ValidFrom, plan.ValidUntil));
    }

    [Fact]
    public void Cannot_be_activated_twice()
    {
        var plan = TestPlans.ActiveSince(Today);

        Assert.IsType<PlanException>(Record.Exception(() => plan.Activate(Today, TestPlans.Now)));
    }

    [Fact]
    public void Ends_the_day_before_it_is_closed()
    {
        var plan = TestPlans.ActiveSince(Today.AddDays(-10));

        plan.Close(Today);

        Assert.Equal((PlanStatus.Closed, Today.AddDays(-1)), (plan.Status, plan.ValidUntil));
    }

    [Fact]
    public void Edits_a_proposal_in_place()
    {
        var plan = TestPlans.Proposal();

        Assert.Same(plan, plan.GetVersionToEdit(Today, TestPlans.Now));
    }

    [Fact]
    public void Edits_in_place_a_plan_that_started_today()
    {
        var plan = TestPlans.ActiveSince(Today);

        Assert.Same(plan, plan.GetVersionToEdit(Today, TestPlans.Now));
    }

    [Fact]
    public void Edits_an_older_plan_through_a_new_version()
    {
        var plan = TestPlans.ActiveSince(Today.AddDays(-10));
        var item = plan.GetMeals()[0].Items[0];

        var next = plan.GetVersionToEdit(Today, TestPlans.Now);
        next.ReplaceItem(item.Id, TestFoods.Yogurt.Serve("small pot", 1));

        Assert.NotEqual(plan.Id, next.Id);
        Assert.Equal((PlanStatus.Closed, Today.AddDays(-1)), (plan.Status, plan.ValidUntil));
        Assert.Equal((PlanStatus.Active, Today), (next.Status, next.ValidFrom));
        Assert.Equal("white-rice", plan.GetItem(item.Id).Portion.FoodCode);
        Assert.Equal("plain-yogurt", next.GetItem(item.Id).Portion.FoodCode);
    }

    [Fact]
    public void A_closed_plan_cannot_be_edited()
    {
        var plan = TestPlans.ActiveSince(Today.AddDays(-10));
        plan.Close(Today);

        Assert.IsType<PlanException>(Record.Exception(() => plan.GetVersionToEdit(Today, TestPlans.Now)));
    }

    [Fact]
    public void Keeps_meals_in_time_order_after_an_edit()
    {
        var plan = TestPlans.Proposal();
        var lunch = plan.GetMeals()[0];

        plan.EditMeal(lunch.Id, " Late lunch ", new TimeOnly(20, 0));

        Assert.Equal(["Dinner", "Late lunch"], plan.GetMeals().Select(meal => meal.Name));
    }

    [Theory]
    [InlineData(" ", "13:00")]
    [InlineData("A name with more than thirty chars", "13:00")]
    [InlineData("Lunch", "19:30")]
    public void Rejects_an_invalid_name_or_a_taken_time(string name, string time)
    {
        var plan = TestPlans.Proposal();
        var lunch = plan.GetMeals()[0];

        var exception = Record.Exception(() => plan.EditMeal(lunch.Id, name, TimeOnly.Parse(time)));

        Assert.IsType<PlanException>(exception);
    }

    [Fact]
    public void Reports_an_unknown_meal_or_item()
    {
        var plan = TestPlans.Proposal();

        Assert.IsType<NotFoundException>(Record.Exception(() => plan.EditMeal(Guid.NewGuid(), "Lunch", new TimeOnly(13, 0))));
        Assert.IsType<NotFoundException>(
            Record.Exception(() => plan.ReplaceItem(Guid.NewGuid(), TestFoods.Rice.Serve("tablespoon", 1))));
    }
}
