using Nutria.Application.Foods;
using Nutria.Application.Foods.Exceptions;
using Nutria.Application.Profiles;

namespace Nutria.Application.Plans.Generate;

public record DraftCheck(IReadOnlyList<PlanMeal> Meals, IReadOnlyList<string> Problems)
{
    private const decimal DayCaloriesTolerance = 0.05m;
    private const decimal ProteinTolerance = 0.10m;
    private const decimal CarbsAndFatTolerance = 0.15m;
    private const decimal MealCaloriesTolerance = 0.15m;

    public bool Passed => Problems.Count == 0;

    public static DraftCheck Run(
        IReadOnlyList<DraftMeal> draft, IReadOnlyList<Food> allowedFoods, Targets targets, int minimumCalories)
    {
        var problems = new List<string>();
        var foods = allowedFoods.ToDictionary(food => food.Code);

        if (draft.Count != targets.Meals.Count)
            problems.Add($"The day must have exactly {targets.Meals.Count} meals.");

        var meals = targets.Meals.Select(target => BuildMeal(target, draft, foods, problems)).ToList();

        if (problems.Count == 0)
            CheckTargets(meals, targets, minimumCalories, problems);

        return new DraftCheck(meals, problems);
    }

    private static PlanMeal BuildMeal(
        MealTarget target, IReadOnlyList<DraftMeal> draft, Dictionary<string, Food> foods, List<string> problems)
    {
        var (name, time) = MealDefaults.For(target.Slot);
        var draftItems = draft.FirstOrDefault(meal => meal.Slot == target.Slot)?.Items ?? [];
        var items = new List<PlanItem>();

        if (draftItems.Count == 0)
            problems.Add($"{name} is missing or empty.");

        foreach (var draftItem in draftItems)
        {
            if (!foods.TryGetValue(draftItem.FoodCode, out var food))
            {
                problems.Add($"{name}: food '{draftItem.FoodCode}' is not in the list.");
                continue;
            }

            try
            {
                items.Add(new PlanItem(Guid.NewGuid(), food.Serve(draftItem.Measure, draftItem.Quantity)));
            }
            catch (FoodException exception)
            {
                problems.Add($"{name}: {exception.Message}");
            }
        }

        return new PlanMeal(Guid.NewGuid(), target.Slot, name, time, target, items);
    }

    private static void CheckTargets(
        IReadOnlyList<PlanMeal> meals, Targets targets, int minimumCalories, List<string> problems)
    {
        var day = Nutrition.Sum(meals.Select(meal => meal.GetNutrition()));

        CheckRange("Day calories", day.Calories, targets.Calories, DayCaloriesTolerance, "kcal", problems);

        if (day.Calories < minimumCalories)
            problems.Add($"Day calories are {day.Calories} kcal, below the minimum of {minimumCalories} kcal.");

        CheckRange("Day protein", day.Macros.ProteinG, targets.Macros.ProteinG, ProteinTolerance, "g", problems);
        CheckRange("Day carbs", day.Macros.CarbsG, targets.Macros.CarbsG, CarbsAndFatTolerance, "g", problems);
        CheckRange("Day fat", day.Macros.FatG, targets.Macros.FatG, CarbsAndFatTolerance, "g", problems);

        foreach (var meal in meals)
            CheckRange(
                $"{meal.Name} calories", meal.GetNutrition().Calories, meal.Target.Calories, MealCaloriesTolerance,
                "kcal", problems);
    }

    private static void CheckRange(
        string label, int actual, int target, decimal tolerance, string unit, List<string> problems)
    {
        var minimum = target * (1 - tolerance);
        var maximum = target * (1 + tolerance);

        if (actual < minimum || actual > maximum)
            problems.Add($"{label} is {actual} {unit}, outside {minimum:0} to {maximum:0} {unit}.");
    }
}
