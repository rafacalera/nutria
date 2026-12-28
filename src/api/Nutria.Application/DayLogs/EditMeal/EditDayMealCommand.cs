namespace Nutria.Application.DayLogs.EditMeal;

public record EditDayMealCommand(DateOnly Date, Guid MealId, string Name, TimeOnly Time, Guid UserId)
    : DayCommand(Date, UserId);
