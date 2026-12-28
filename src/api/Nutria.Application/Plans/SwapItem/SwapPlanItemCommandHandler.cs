using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Foods;
using Nutria.Application.Plans.Outputs;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Application.Plans.SwapItem;

public class SwapPlanItemCommandHandler(ISender sender, IPlanRepository plans, DietReader dietReader)
    : CommandHandler<SwapPlanItemCommand, PlanOutput>(sender)
{
    protected override async Task<(PlanOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        SwapPlanItemCommand command, CancellationToken cancellationToken)
    {
        var plan = await plans.RequireProposalAsync(command.UserId, cancellationToken);
        var diet = await dietReader.ReadAsync(command.UserId, cancellationToken);

        var swap = SwapCheck.Run(plan.GetItem(command.ItemId).Portion, command.Replacement, diet.AllowedFoods);
        plan.ReplaceItem(command.ItemId, swap.Portion);

        plans.Store(plan);
        await plans.SaveChangesAsync(cancellationToken);

        return (PlanOutput.Create(plan), plan.GetEvents());
    }
}
