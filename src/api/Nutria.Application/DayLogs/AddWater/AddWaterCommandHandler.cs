using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;

namespace Nutria.Application.DayLogs.AddWater;

public class AddWaterCommandHandler(ISender sender, IDayLogRepository days, TimeProvider timeProvider)
    : DayCommandHandler<AddWaterCommand>(sender, days, timeProvider)
{
    private readonly TimeProvider _timeProvider = timeProvider;

    protected override Task ChangeAsync(DayLog day, AddWaterCommand command, CancellationToken cancellationToken)
    {
        day.AddWater(command.Ml, _timeProvider.GetUtcNow());
        return Task.CompletedTask;
    }
}
