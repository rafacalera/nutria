namespace Nutria.Application.DayLogs.AddWater;

public record AddWaterCommand(DateOnly Date, int Ml, Guid UserId) : DayCommand(Date, UserId);
