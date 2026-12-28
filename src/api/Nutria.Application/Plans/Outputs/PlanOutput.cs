using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Application.Plans.Outputs;

public record PlanOutput(
    Guid Id,
    PlanStatus Status,
    DateOnly? ValidFrom,
    Targets Targets,
    Nutrition Total,
    IReadOnlyList<PlanMealOutput> Meals)
{
    public static PlanOutput Create(Plan plan)
    {
        var meals = plan.GetMeals();

        return new PlanOutput(
            plan.Id,
            plan.Status,
            plan.ValidFrom,
            plan.Targets,
            Nutrition.Sum(meals.Select(meal => meal.GetNutrition())),
            [.. meals.Select(meal => new PlanMealOutput(
                meal.Id, meal.Name, meal.Time, meal.Target, meal.GetNutrition(), meal.Items))]);
    }
}
