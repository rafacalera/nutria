using Nutria.Application.Plans.Generate;

namespace Nutria.Application.DayLogs.AddOffPlanMeal;

public record AddOffPlanMealCommand(
    DateOnly Date, string Name, TimeOnly Time, IReadOnlyList<DraftItem> Items, Guid UserId) : DayCommand(Date, UserId);
