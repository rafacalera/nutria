using Nutria.Application.Plans.Generate;

namespace Nutria.Application.DayLogs.SwapItem;

public record SwapDayItemCommand(
    DateOnly Date, Guid ItemId, DraftItem Replacement, SwapScope Scope, Guid UserId) : DayCommand(Date, UserId);
