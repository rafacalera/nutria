using System.Globalization;
using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Adapters.Ai;

internal static class PromptText
{
    public static string DescribeFoods(IEnumerable<Food> foods) =>
        string.Join('\n', foods.OrderBy(food => food.Group).ThenBy(food => food.Code).Select(Describe));

    public static string Describe(FoodPortion portion) => string.Create(
        CultureInfo.InvariantCulture,
        $"{portion.Name} ({portion.FoodCode}), {portion.Quantity:0.##} {portion.MeasureLabel}, " +
        $"{portion.Nutrition.Calories} kcal, {Describe(portion.Nutrition.Macros)}");

    public static string Describe(Macros macros) =>
        $"protein {macros.ProteinG} g, carbs {macros.CarbsG} g, fat {macros.FatG} g";

    public static string Describe(IReadOnlyCollection<Restriction> restrictions) =>
        restrictions.Count == 0 ? "none" : "no " + string.Join(", no ", restrictions).ToLowerInvariant();

    private static string Describe(Food food) =>
        $"{food.Code} | {food.Name} | {food.Group} | " +
        string.Join("; ", food.Measures.Select(measure => Describe(food, measure)));

    private static string Describe(Food food, HouseholdMeasure measure)
    {
        var factor = measure.Amount / 100m;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"1 {measure.Name} = {food.Per100.Calories * factor:0.#} kcal, P {food.Per100.ProteinG * factor:0.#}, " +
            $"C {food.Per100.CarbsG * factor:0.#}, F {food.Per100.FatG * factor:0.#}");
    }
}
