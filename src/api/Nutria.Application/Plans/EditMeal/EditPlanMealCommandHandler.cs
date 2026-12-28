using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Plans.Outputs;
using Nutria.Application.Plans.Ports;

namespace Nutria.Application.Plans.EditMeal;

public class EditPlanMealCommandHandler(ISender sender, IPlanRepository plans)
    : CommandHandler<EditPlanMealCommand, PlanOutput>(sender)
{
    protected override async Task<(PlanOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        EditPlanMealCommand command, CancellationToken cancellationToken)
    {
        var plan = await plans.RequireProposalAsync(command.UserId, cancellationToken);
        plan.EditMeal(command.MealId, command.Name, command.Time);

        plans.Store(plan);
        await plans.SaveChangesAsync(cancellationToken);

        return (PlanOutput.Create(plan), plan.GetEvents());
    }
}
