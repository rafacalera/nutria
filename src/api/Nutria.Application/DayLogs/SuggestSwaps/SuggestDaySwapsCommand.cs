using Nutria.Application.Commons.Commands;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Application.DayLogs.SuggestSwaps;

public record SuggestDaySwapsCommand(DateOnly Date, Guid ItemId, Guid UserId)
    : Command<IReadOnlyList<SwapOption>>(UserId);
