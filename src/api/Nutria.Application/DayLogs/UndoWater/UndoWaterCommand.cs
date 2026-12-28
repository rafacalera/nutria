namespace Nutria.Application.DayLogs.UndoWater;

public record UndoWaterCommand(DateOnly Date, Guid UserId) : DayCommand(Date, UserId);
