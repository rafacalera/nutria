namespace Nutria.Application.DayLogs.ChangeItem;

public record ChangeItemCommand(DateOnly Date, Guid ItemId, bool Eaten, decimal Quantity, Guid UserId)
    : DayCommand(Date, UserId);
