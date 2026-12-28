using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Extensions;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Outputs;
using Nutria.Application.DayLogs.Ports;

namespace Nutria.Application.DayLogs;

public abstract class DayCommandHandler<TCommand>(ISender sender, IDayLogRepository days, TimeProvider timeProvider)
    : CommandHandler<TCommand, DayOutput>(sender)
    where TCommand : DayCommand
{
    protected sealed override async Task<(DayOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        TCommand command, CancellationToken cancellationToken)
    {
        var day = await days.GetByDateAsync(command.UserId, command.Date, cancellationToken) ??
            throw new NotFoundException("Open this day before changing it.");

        await ChangeAsync(day, command, cancellationToken);

        days.Store(day);
        await days.SaveChangesAsync(cancellationToken);

        return (DayOutput.Create(day, timeProvider.GetToday()), day.GetEvents());
    }

    protected abstract Task ChangeAsync(DayLog day, TCommand command, CancellationToken cancellationToken);
}
