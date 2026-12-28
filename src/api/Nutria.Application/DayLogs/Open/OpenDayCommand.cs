namespace Nutria.Application.DayLogs.Open;

public record OpenDayCommand(DateOnly Date, Guid UserId) : DayCommand(Date, UserId);
