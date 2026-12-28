using Nutria.Application.Foods;

namespace Nutria.Application.DayLogs.Outputs;

public record MealLogOutput(
    Guid Id,
    string Name,
    TimeOnly Time,
    MealStatus Status,
    MealOrigin Origin,
    Nutrition Nutrition,
    Nutrition Eaten,
    IReadOnlyList<ItemLogOutput> Items);
