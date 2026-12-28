using Nutria.Application.Plans.Exceptions;

namespace Nutria.Application.Plans;

internal static class MealSchedule
{
    private const int MaximumNameLength = 30;

    public static string CheckName(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length is 0 or > MaximumNameLength)
            throw new PlanException($"The meal name is required and has at most {MaximumNameLength} characters.");

        return trimmed;
    }

    public static void CheckTime(TimeOnly time, IEnumerable<TimeOnly> otherMealTimes)
    {
        if (otherMealTimes.Contains(time))
            throw new PlanException($"There is already a meal at {time:HH\\:mm}.");
    }
}
