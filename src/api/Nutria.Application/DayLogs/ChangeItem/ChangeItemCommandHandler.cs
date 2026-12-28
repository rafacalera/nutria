using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.Foods.Ports;

namespace Nutria.Application.DayLogs.ChangeItem;

public class ChangeItemCommandHandler(
    ISender sender, IDayLogRepository days, IFoodRepository foods, TimeProvider timeProvider)
    : DayCommandHandler<ChangeItemCommand>(sender, days, timeProvider)
{
    protected override async Task ChangeAsync(
        DayLog day, ChangeItemCommand command, CancellationToken cancellationToken)
    {
        var item = day.GetItem(command.ItemId);

        if (command.Quantity != item.Portion.Quantity)
        {
            var food = await foods.GetByCodeAsync(item.Portion.FoodCode, cancellationToken) ??
                throw new NotFoundException("This food is no longer in the database.");
            day.ReplacePortion(command.ItemId, food.Serve(item.Portion.Measure, command.Quantity));
        }

        if (command.Eaten != item.Eaten)
            day.SetItemEaten(command.ItemId, command.Eaten);
    }
}
