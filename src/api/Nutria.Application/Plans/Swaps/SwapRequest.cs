using Nutria.Application.Foods;

namespace Nutria.Application.Plans.Swaps;

public record SwapRequest(
    FoodPortion Original, string MealName, IReadOnlyList<FoodPortion> MealPortions, IReadOnlyList<Food> Foods);
