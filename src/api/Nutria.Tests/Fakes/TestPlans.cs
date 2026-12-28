using Nutria.Application.Commons;
using Nutria.Application.Foods;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Builders;
using Nutria.Application.Profiles;

namespace Nutria.Tests.Fakes;

public static class TestPlans
{
    public static readonly Guid UserId = Guid.Parse("8f0f6a4e-2f5b-4a59-9d0c-6c1b8f0d7a11");
    public static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = new(2026, 12, 28);

    public static readonly Targets Targets = new(
        2000, 2500, new Macros(120, 240, 62),
        [
            new MealTarget(MealSlot.Lunch, 1000, new Macros(60, 120, 31)),
            new MealTarget(MealSlot.Dinner, 1000, new Macros(60, 120, 31))
        ]);

    public static Plan Proposal(Guid? userId = null) => new(
        PlanBuilder
            .Create(
                Targets,
                [
                    Meal(MealSlot.Lunch, TestFoods.Rice.Serve("tablespoon", 4), TestFoods.Chicken.Serve("medium fillet", 1)),
                    Meal(MealSlot.Dinner, TestFoods.Yogurt.Serve("small pot", 1))
                ],
                new AiSource("OpenAI", "test-model", "v1"))
            .SetUserId(userId ?? UserId)
            .SetProfileId(Guid.NewGuid())
            .SetTimestamp(Now));

    public static Plan ActiveSince(DateOnly date)
    {
        var plan = Proposal();
        plan.Activate(date, Now);
        return plan;
    }

    private static PlanMeal Meal(MealSlot slot, params FoodPortion[] portions)
    {
        var (name, time) = MealDefaults.For(slot);

        return new PlanMeal(
            Guid.NewGuid(), slot, name, time, Targets.Meals.Single(meal => meal.Slot == slot),
            [.. portions.Select(portion => new PlanItem(Guid.NewGuid(), portion))]);
    }
}
