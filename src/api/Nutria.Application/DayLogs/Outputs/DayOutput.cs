using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Application.DayLogs.Outputs;

public record DayOutput(
    DateOnly Date,
    bool IsToday,
    Targets Targets,
    Nutrition Total,
    Nutrition Eaten,
    int WaterMl,
    IReadOnlyList<MealLogOutput> Meals)
{
    public static DayOutput Create(DayLog day, DateOnly today) => new(
        day.Date,
        day.Date == today,
        day.Targets,
        day.GetNutrition(),
        day.GetEaten(),
        day.GetWaterMl(),
        [.. day.Meals.Select(meal => new MealLogOutput(
            meal.Id, meal.Name, meal.Time, meal.Status, meal.Origin, meal.GetNutrition(), meal.GetEaten(),
            [.. meal.Items.Select(item => new ItemLogOutput(
                item.Id, item.Planned, item.Portion, item.Eaten, item.IsInPlan))]))]);
}
