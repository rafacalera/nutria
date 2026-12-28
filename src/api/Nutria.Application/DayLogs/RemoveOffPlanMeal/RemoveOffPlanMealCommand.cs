namespace Nutria.Application.DayLogs.RemoveOffPlanMeal;

public record RemoveOffPlanMealCommand(DateOnly Date, Guid MealId, Guid UserId) : DayCommand(Date, UserId);
