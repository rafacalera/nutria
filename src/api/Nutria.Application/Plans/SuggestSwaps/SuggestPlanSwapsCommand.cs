using Nutria.Application.Commons.Commands;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Application.Plans.SuggestSwaps;

public record SuggestPlanSwapsCommand(Guid ItemId, Guid UserId) : Command<IReadOnlyList<SwapOption>>(UserId);
