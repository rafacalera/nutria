namespace Nutria.Application.DayLogs.SetMealStatus;

public record SetMealStatusCommand(DateOnly Date, Guid MealId, MealStatus Status, Guid UserId)
    : DayCommand(Date, UserId);
