using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Exceptions;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.Foods;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Application.DayLogs.SwapItem;

public class SwapDayItemCommandHandler(
    ISender sender,
    IDayLogRepository days,
    DietReader dietReader,
    ActivePlanEditor activePlan,
    TimeProvider timeProvider) : DayCommandHandler<SwapDayItemCommand>(sender, days, timeProvider)
{
    protected override async Task ChangeAsync(
        DayLog day, SwapDayItemCommand command, CancellationToken cancellationToken)
    {
        var item = day.GetItem(command.ItemId);
        var diet = await dietReader.ReadAsync(command.UserId, cancellationToken);
        var portion = SwapCheck.Run(item.Portion, command.Replacement, diet.AllowedFoods).Portion;

        if (command.Scope == SwapScope.Day)
        {
            day.ReplacePortion(item.Id, portion);
            return;
        }

        if (!item.IsInPlan)
            throw new DayLogException("This item is not in the plan in this amount. Swap it only for this day.");

        await activePlan.EditFromAsync(
            day, plan => plan.ReplaceItem(item.PlanItemId!.Value, portion), cancellationToken);
        day.ReplacePlannedPortion(item.Id, portion);
    }
}
