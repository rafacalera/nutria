using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;

namespace Nutria.Application.DayLogs.UndoWater;

public class UndoWaterCommandHandler(ISender sender, IDayLogRepository days, TimeProvider timeProvider)
    : DayCommandHandler<UndoWaterCommand>(sender, days, timeProvider)
{
    protected override Task ChangeAsync(DayLog day, UndoWaterCommand command, CancellationToken cancellationToken)
    {
        day.UndoWater();
        return Task.CompletedTask;
    }
}
