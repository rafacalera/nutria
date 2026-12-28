using Nutria.Application.Foods;
using Nutria.Application.Plans;
using Nutria.Application.Profiles;

namespace Nutria.Application.DayLogs;

public record MealLog(
    Guid Id,
    Guid? PlanMealId,
    MealSlot? Slot,
    string Name,
    TimeOnly Time,
    MealStatus Status,
    MealOrigin Origin,
    IReadOnlyList<ItemLog> Items)
{
    public static MealLog Create(PlanMeal meal) => new(
        Guid.NewGuid(), meal.Id, meal.Slot, meal.Name, meal.Time, MealStatus.Pending, MealOrigin.Plan,
        [.. meal.Items.Select(item => new ItemLog(Guid.NewGuid(), item.Id, item.Portion, item.Portion, Eaten: false))]);

    public bool IsLogged => Status != MealStatus.Pending || Items.Any(item => item.Eaten);

    public Nutrition GetNutrition() => Nutrition.Sum(Items.Select(item => item.Portion.Nutrition));

    public Nutrition GetEaten() =>
        Nutrition.Sum(Items.Where(item => item.Eaten).Select(item => item.Portion.Nutrition));

    public MealLog WithStatus(MealStatus status) => this with
    {
        Status = status,
        Items = [.. Items.Select(item => item with { Eaten = status == MealStatus.Done })]
    };

    public MealLog WithItemEaten(Guid itemId, bool eaten)
    {
        var changed = WithItem(itemId, item => item with { Eaten = eaten });
        var isDone = Status == MealStatus.Done
            ? changed.Items.Any(item => item.Eaten)
            : changed.Items.All(item => item.Eaten);

        return changed with { Status = isDone ? MealStatus.Done : MealStatus.Pending };
    }

    public MealLog WithItem(Guid itemId, Func<ItemLog, ItemLog> change) => this with
    {
        Items = [.. Items.Select(item => item.Id == itemId ? change(item) : item)]
    };

    public MealLog DetachedFromPlan() => this with
    {
        PlanMealId = null,
        Items = [.. Items.Select(item => item with { PlanItemId = null })]
    };
}
