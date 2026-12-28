namespace Nutria.Application.Profiles;

internal static class MealSplit
{
    private static readonly Dictionary<int, (MealSlot Slot, decimal Share)[]> SharesByMealsPerDay = new()
    {
        [2] = [(MealSlot.Lunch, 0.50m), (MealSlot.Dinner, 0.50m)],
        [3] = [(MealSlot.Breakfast, 0.25m), (MealSlot.Lunch, 0.40m), (MealSlot.Dinner, 0.35m)],
        [4] =
        [
            (MealSlot.Breakfast, 0.22m), (MealSlot.Lunch, 0.33m),
            (MealSlot.AfternoonSnack, 0.15m), (MealSlot.Dinner, 0.30m)
        ],
        [5] =
        [
            (MealSlot.Breakfast, 0.20m), (MealSlot.MorningSnack, 0.10m), (MealSlot.Lunch, 0.30m),
            (MealSlot.AfternoonSnack, 0.10m), (MealSlot.Dinner, 0.30m)
        ],
        [6] =
        [
            (MealSlot.Breakfast, 0.20m), (MealSlot.MorningSnack, 0.10m), (MealSlot.Lunch, 0.25m),
            (MealSlot.AfternoonSnack, 0.10m), (MealSlot.Dinner, 0.25m), (MealSlot.EveningSnack, 0.10m)
        ]
    };

    public static bool Supports(int mealsPerDay) => SharesByMealsPerDay.ContainsKey(mealsPerDay);

    public static IReadOnlyList<MealTarget> Calculate(int mealsPerDay, int calories, Macros macros)
    {
        if (!SharesByMealsPerDay.TryGetValue(mealsPerDay, out var shares))
            throw new ArgumentOutOfRangeException(
                nameof(mealsPerDay), mealsPerDay, "Meals per day must be between 2 and 6.");

        return [.. shares.Select(meal => new MealTarget(
            meal.Slot,
            (calories * meal.Share).ToNearestInt(),
            Scale(macros, meal.Share)))];
    }

    private static Macros Scale(Macros macros, decimal share) => new(
        ProteinG: (macros.ProteinG * share).ToNearestInt(),
        CarbsG: (macros.CarbsG * share).ToNearestInt(),
        FatG: (macros.FatG * share).ToNearestInt());
}
