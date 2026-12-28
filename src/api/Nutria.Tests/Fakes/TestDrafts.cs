using Nutria.Application.Plans.Generate;

namespace Nutria.Tests.Fakes;

public static class TestDrafts
{
    /// <summary>Reaches any target with rice for the carbs, chicken for the protein, and oil for the fat.</summary>
    public static IReadOnlyList<DraftMeal> OnTarget(DayRequest request)
    {
        var macros = request.Targets.Macros;
        var rice = macros.CarbsG / 28.1m * 100m;
        var chicken = (macros.ProteinG - rice * 0.025m) / 32m * 100m;
        var oil = macros.FatG - rice * 0.002m - chicken * 0.025m;

        return [.. request.Targets.Meals.Select(meal =>
        {
            var share = (decimal)meal.Calories / request.Targets.Calories;

            return new DraftMeal(meal.Slot,
            [
                new DraftItem("white-rice", "tablespoon", Math.Round(rice * share / 25m, 1)),
                new DraftItem("grilled-chicken-breast", "medium fillet", Math.Round(chicken * share / 120m, 2)),
                new DraftItem("olive-oil", "teaspoon", Math.Round(oil * share / 4m, 1))
            ]);
        })];
    }
}
