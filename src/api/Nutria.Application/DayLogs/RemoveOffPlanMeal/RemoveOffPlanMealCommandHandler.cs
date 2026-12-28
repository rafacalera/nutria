using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;

namespace Nutria.Application.DayLogs.RemoveOffPlanMeal;

public class RemoveOffPlanMealCommandHandler(ISender sender, IDayLogRepository days, TimeProvider timeProvider)
    : DayCommandHandler<RemoveOffPlanMealCommand>(sender, days, timeProvider)
{
    protected override Task ChangeAsync(
        DayLog day, RemoveOffPlanMealCommand command, CancellationToken cancellationToken)
    {
        day.RemoveOffPlanMeal(command.MealId);
        return Task.CompletedTask;
    }
}
