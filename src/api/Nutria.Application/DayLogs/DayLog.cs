using Nutria.Application.Commons.Aggregates;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.DayLogs.Builders;
using Nutria.Application.DayLogs.Exceptions;
using Nutria.Application.Foods;
using Nutria.Application.Plans;
using Nutria.Application.Profiles;

namespace Nutria.Application.DayLogs;

public class DayLog : Entity
{
    private const int MaximumWaterMl = 2000;

    private DayLog()
    {
    }

    public DayLog(DayLogBuilder builder) : base(builder)
    {
        UserId = builder.UserId;
        Date = builder.Date;
        PlanId = builder.Plan.Id;
        Targets = builder.Plan.Targets;
        Meals = [.. builder.Plan.GetMeals().Select(MealLog.Create)];
    }

    public Guid UserId { get; private set; }
    public DateOnly Date { get; private set; }
    public Guid PlanId { get; private set; }
    public Targets Targets { get; private set; } = null!;
    public IReadOnlyList<MealLog> Meals { get; private set; } = [];
    public IReadOnlyList<WaterLog> Water { get; private set; } = [];

    public Nutrition GetNutrition() => Nutrition.Sum(Meals.Select(meal => meal.GetNutrition()));

    public Nutrition GetEaten() => Nutrition.Sum(Meals.Select(meal => meal.GetEaten()));

    public int GetWaterMl() => Water.Sum(water => water.Ml);

    public MealLog GetMeal(Guid mealId) =>
        Meals.FirstOrDefault(meal => meal.Id == mealId) ??
        throw new NotFoundException("This meal is not in the day.");

    public MealLog GetMealOf(Guid itemId) =>
        Meals.FirstOrDefault(meal => meal.Items.Any(item => item.Id == itemId)) ??
        throw new NotFoundException("This item is not in the day.");

    public ItemLog GetItem(Guid itemId) => GetMealOf(itemId).Items.First(item => item.Id == itemId);

    public void SetMealStatus(Guid mealId, MealStatus status)
    {
        var meal = GetMeal(mealId);

        Replace(meal, meal.WithStatus(status));
    }

    public void SetItemEaten(Guid itemId, bool eaten)
    {
        var meal = GetMealOf(itemId);

        Replace(meal, meal.WithItemEaten(itemId, eaten));
    }

    public void ReplacePortion(Guid itemId, FoodPortion portion)
    {
        var meal = GetMealOf(itemId);

        Replace(meal, meal.WithItem(itemId, item => item with { Portion = portion }));
    }

    public void ReplacePlannedPortion(Guid itemId, FoodPortion portion)
    {
        var meal = GetMealOf(itemId);

        Replace(meal, meal.WithItem(itemId, item => item with { Planned = portion, Portion = portion }));
    }

    public void UseVersion(Plan version) => PlanId = version.Id;

    public void EditMeal(Guid mealId, string name, TimeOnly time)
    {
        var meal = GetMeal(mealId);
        var checkedName = MealSchedule.CheckName(name);
        MealSchedule.CheckTime(
            time,
            Meals
                .Where(other => other.Id != mealId && other.Origin == MealOrigin.Plan)
                .Select(other => other.Time));

        Replace(meal, meal with { Name = checkedName, Time = time });
    }

    public void AddOffPlanMeal(string name, TimeOnly time, IReadOnlyList<FoodPortion> portions)
    {
        if (portions.Count == 0)
            throw new DayLogException("Add at least one food to the meal.");

        var meal = new MealLog(
            Guid.NewGuid(), PlanMealId: null, Slot: null, MealSchedule.CheckName(name), time, MealStatus.Done,
            MealOrigin.OffPlan,
            [.. portions.Select(
                portion => new ItemLog(Guid.NewGuid(), PlanItemId: null, Planned: null, portion, Eaten: true))]);

        Meals = InTimeOrder([.. Meals, meal]);
    }

    public void RemoveOffPlanMeal(Guid mealId)
    {
        var meal = GetMeal(mealId);
        if (meal.Origin != MealOrigin.OffPlan)
            throw new DayLogException("Only off-plan meals can be removed. Skip the meal instead.");

        Meals = [.. Meals.Where(other => other != meal)];
    }

    public void AddWater(int ml, DateTimeOffset time)
    {
        if (ml is <= 0 or > MaximumWaterMl)
            throw new DayLogException($"The amount of water must be above 0 and up to {MaximumWaterMl} ml.");

        Water = [.. Water, new WaterLog(ml, time)];
    }

    public void UndoWater() => Water = [.. Water.SkipLast(1)];

    public void FollowPlan(Plan plan)
    {
        var kept = Meals
            .Where(meal => meal.IsLogged || meal.Origin == MealOrigin.OffPlan)
            .Select(meal => meal.DetachedFromPlan())
            .ToList();
        var added = plan
            .GetMeals()
            .Where(meal => kept.All(logged => logged.Slot != meal.Slot))
            .Select(MealLog.Create);

        PlanId = plan.Id;
        Targets = plan.Targets;
        Meals = InTimeOrder([.. kept, .. added]);
    }

    private void Replace(MealLog current, MealLog next) =>
        Meals = InTimeOrder(Meals.Select(meal => meal == current ? next : meal));

    private static IReadOnlyList<MealLog> InTimeOrder(IEnumerable<MealLog> meals) =>
        [.. meals.OrderBy(meal => meal.Time)];
}
