using Nutria.Application.Profiles;

namespace Nutria.Application.Plans;

public static class MealDefaults
{
    public static (string Name, TimeOnly Time) For(MealSlot slot) => slot switch
    {
        MealSlot.Breakfast => ("Breakfast", new TimeOnly(7, 30)),
        MealSlot.MorningSnack => ("Morning snack", new TimeOnly(10, 0)),
        MealSlot.Lunch => ("Lunch", new TimeOnly(12, 30)),
        MealSlot.AfternoonSnack => ("Afternoon snack", new TimeOnly(16, 0)),
        MealSlot.Dinner => ("Dinner", new TimeOnly(19, 30)),
        MealSlot.EveningSnack => ("Evening snack", new TimeOnly(22, 0)),
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unknown meal.")
    };
}
