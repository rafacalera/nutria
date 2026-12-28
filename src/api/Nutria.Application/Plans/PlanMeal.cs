using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Application.Plans;

public record PlanMeal(
    Guid Id, MealSlot Slot, string Name, TimeOnly Time, MealTarget Target, IReadOnlyList<PlanItem> Items)
{
    public Nutrition GetNutrition() => Nutrition.Sum(Items.Select(item => item.Portion.Nutrition));
}
