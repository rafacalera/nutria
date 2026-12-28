using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;

namespace Nutria.Application.DayLogs.SetMealStatus;

public class SetMealStatusCommandHandler(ISender sender, IDayLogRepository days, TimeProvider timeProvider)
    : DayCommandHandler<SetMealStatusCommand>(sender, days, timeProvider)
{
    protected override Task ChangeAsync(
        DayLog day, SetMealStatusCommand command, CancellationToken cancellationToken)
    {
        day.SetMealStatus(command.MealId, command.Status);
        return Task.CompletedTask;
    }
}
