using Nutria.Application.Commons.Extensions;
using Nutria.Application.DayLogs.Exceptions;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Ports;

namespace Nutria.Application.DayLogs;

public class ActivePlanEditor(IPlanRepository plans, TimeProvider timeProvider)
{
    public async Task EditFromAsync(DayLog day, Action<Plan> edit, CancellationToken cancellationToken)
    {
        var today = timeProvider.GetToday();
        if (day.Date != today)
            throw new DayLogException("The whole plan can only be changed from today.");

        var active = await plans.GetActiveAsync(day.UserId, cancellationToken) ??
            throw new DayLogException("There is no active plan to change.");

        var version = active.GetVersionToEdit(today, timeProvider.GetUtcNow());
        edit(version);

        plans.Store(active);
        plans.Store(version);
        day.UseVersion(version);
    }
}
