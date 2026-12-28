using Nutria.Application.Foods;
using Nutria.Application.Plans.Generate;

namespace Nutria.Application.Plans.Swaps;

public static class SwapCheck
{
    private const int MaximumCaloriesDifference = 50;

    public static SwapOption Run(FoodPortion original, DraftItem candidate, IReadOnlyList<Food> allowedFoods)
    {
        if (candidate.FoodCode == original.FoodCode)
            throw new SwapException("Pick a different food.");

        var food = allowedFoods.FirstOrDefault(food => food.Code == candidate.FoodCode) ??
            throw new SwapException("This food is not available for your restrictions.");

        var portion = food.Serve(candidate.Measure, candidate.Quantity);
        var difference = portion.Nutrition.Calories - original.Nutrition.Calories;
        if (Math.Abs(difference) > MaximumCaloriesDifference)
            throw new SwapException(
                $"A swap must stay within {MaximumCaloriesDifference} kcal of the original item.");

        return new SwapOption(portion, difference);
    }
}
