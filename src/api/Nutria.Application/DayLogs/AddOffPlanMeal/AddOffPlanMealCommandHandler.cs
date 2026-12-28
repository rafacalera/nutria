using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.Foods;
using Nutria.Application.Foods.Ports;

namespace Nutria.Application.DayLogs.AddOffPlanMeal;

public class AddOffPlanMealCommandHandler(
    ISender sender, IDayLogRepository days, IFoodRepository foods, TimeProvider timeProvider)
    : DayCommandHandler<AddOffPlanMealCommand>(sender, days, timeProvider)
{
    protected override async Task ChangeAsync(
        DayLog day, AddOffPlanMealCommand command, CancellationToken cancellationToken)
    {
        var portions = new List<FoodPortion>();

        foreach (var item in command.Items)
        {
            var food = await foods.GetByCodeAsync(item.FoodCode, cancellationToken) ??
                throw new NotFoundException($"There is no food '{item.FoodCode}'.");
            portions.Add(food.Serve(item.Measure, item.Quantity));
        }

        day.AddOffPlanMeal(command.Name, command.Time, portions);
    }
}
