using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Application.Plans.SuggestSwaps;

public class SuggestPlanSwapsCommandHandler(ISender sender, IPlanRepository plans, SwapFinder swaps)
    : CommandHandler<SuggestPlanSwapsCommand, IReadOnlyList<SwapOption>>(sender)
{
    protected override async Task<(IReadOnlyList<SwapOption> Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        SuggestPlanSwapsCommand command, CancellationToken cancellationToken)
    {
        var plan = await plans.RequireProposalAsync(command.UserId, cancellationToken);
        var meal = plan.GetMealOf(command.ItemId);

        var options = await swaps.FindAsync(
            command.UserId,
            plan.GetItem(command.ItemId).Portion,
            meal.Name,
            [.. meal.Items.Select(item => item.Portion)],
            cancellationToken);

        return (options, []);
    }
}
