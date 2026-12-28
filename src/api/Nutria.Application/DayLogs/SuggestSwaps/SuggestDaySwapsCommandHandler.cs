using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Application.DayLogs.SuggestSwaps;

public class SuggestDaySwapsCommandHandler(ISender sender, IDayLogRepository days, SwapFinder swaps)
    : CommandHandler<SuggestDaySwapsCommand, IReadOnlyList<SwapOption>>(sender)
{
    protected override async Task<(IReadOnlyList<SwapOption> Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        SuggestDaySwapsCommand command, CancellationToken cancellationToken)
    {
        var day = await days.GetByDateAsync(command.UserId, command.Date, cancellationToken) ??
            throw new NotFoundException("Open this day before changing it.");
        var meal = day.GetMealOf(command.ItemId);

        var options = await swaps.FindAsync(
            command.UserId,
            day.GetItem(command.ItemId).Portion,
            meal.Name,
            [.. meal.Items.Select(item => item.Portion)],
            cancellationToken);

        return (options, []);
    }
}
