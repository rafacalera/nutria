using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Extensions;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Builders;
using Nutria.Application.DayLogs.Exceptions;
using Nutria.Application.DayLogs.Outputs;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.Plans.Ports;

namespace Nutria.Application.DayLogs.Open;

public class OpenDayCommandHandler(
    ISender sender, IDayLogRepository days, IPlanRepository plans, TimeProvider timeProvider)
    : CommandHandler<OpenDayCommand, DayOutput>(sender)
{
    protected override async Task<(DayOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        OpenDayCommand command, CancellationToken cancellationToken)
    {
        var today = timeProvider.GetToday();
        if (command.Date > today)
            throw new DayLogException("A future day cannot be opened.");

        var day = await days.GetByDateAsync(command.UserId, command.Date, cancellationToken) ??
            await CreateAsync(command, cancellationToken);

        return (DayOutput.Create(day, today), day.GetEvents());
    }

    private async Task<DayLog> CreateAsync(OpenDayCommand command, CancellationToken cancellationToken)
    {
        var plan = await plans.GetValidOnAsync(command.UserId, command.Date, cancellationToken) ??
            throw new NotFoundException("There was no plan on this day.");

        var day = new DayLog(DayLogBuilder.Create(plan, command.Date, timeProvider.GetUtcNow()));
        days.Store(day);

        try
        {
            await days.SaveChangesAsync(cancellationToken);
            return day;
        }
        catch (ConflictException)
        {
            return await days.GetByDateAsync(command.UserId, command.Date, cancellationToken) ?? throw new
                ConflictException("This day changed while it was being opened. Try again.");
        }
    }
}
