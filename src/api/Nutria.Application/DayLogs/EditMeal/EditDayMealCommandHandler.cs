using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;

namespace Nutria.Application.DayLogs.EditMeal;

public class EditDayMealCommandHandler(
    ISender sender, IDayLogRepository days, ActivePlanEditor activePlan, TimeProvider timeProvider)
    : DayCommandHandler<EditDayMealCommand>(sender, days, timeProvider)
{
    protected override async Task ChangeAsync(
        DayLog day, EditDayMealCommand command, CancellationToken cancellationToken)
    {
        if (day.GetMeal(command.MealId).PlanMealId is { } planMealId)
            await activePlan.EditFromAsync(
                day, plan => plan.EditMeal(planMealId, command.Name, command.Time), cancellationToken);

        day.EditMeal(command.MealId, command.Name, command.Time);
    }
}
