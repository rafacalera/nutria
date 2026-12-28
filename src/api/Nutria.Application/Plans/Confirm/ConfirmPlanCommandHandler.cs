using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Extensions;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.Plans.Outputs;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Profiles.Ports;

namespace Nutria.Application.Plans.Confirm;

public class ConfirmPlanCommandHandler(
    ISender sender,
    IPlanRepository plans,
    IProfileRepository profiles,
    IDayLogRepository days,
    TimeProvider timeProvider) : CommandHandler<ConfirmPlanCommand, PlanOutput>(sender)
{
    protected override async Task<(PlanOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        ConfirmPlanCommand command, CancellationToken cancellationToken)
    {
        var today = timeProvider.GetToday();
        var plan = await plans.RequireProposalAsync(command.UserId, cancellationToken);

        var profile = await profiles.GetCurrentAsync(command.UserId, cancellationToken);
        if (profile?.Id != plan.ProfileId)
            throw new ConflictException("Your profile changed after this proposal. Generate a new plan.");

        if (await plans.GetActiveAsync(command.UserId, cancellationToken) is { } active)
        {
            active.Close(today);
            plans.Store(active);
        }

        plan.Activate(today, timeProvider.GetUtcNow());
        plans.Store(plan);

        if (await days.GetByDateAsync(command.UserId, today, cancellationToken) is { } day)
        {
            day.FollowPlan(plan);
            days.Store(day);
        }

        await plans.SaveChangesAsync(cancellationToken);

        return (PlanOutput.Create(plan), plan.GetEvents());
    }
}
