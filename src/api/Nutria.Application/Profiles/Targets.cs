namespace Nutria.Application.Profiles;

public record Targets(int Calories, int WaterMl, Macros Macros, IReadOnlyList<MealTarget> Meals)
{
    private const decimal WaterMlPerKg = 35m;
    private const decimal CalorieStep = 50m;

    public static Targets Calculate(BodyProfile body, int mealsPerDay, DateOnly today)
    {
        var calories = CalculateCalories(body, today);
        var macros = MacroSplit.Calculate(body, calories);

        return new Targets(
            calories,
            (body.WeightKg * WaterMlPerKg).ToNearestInt(),
            macros,
            MealSplit.Calculate(mealsPerDay, calories, macros));
    }

    private static int CalculateCalories(BodyProfile body, DateOnly today)
    {
        var calories = BasalCalories(body, today) * ActivityFactor(body.Activity) * GoalFactor(body.Goal);
        var rounded = (calories / CalorieStep).ToNearestInt() * (int)CalorieStep;

        return Math.Max(MinimumCalories(body.Sex), rounded);
    }

    private static decimal BasalCalories(BodyProfile body, DateOnly today) =>
        10m * body.WeightKg + 6.25m * body.HeightCm - 5m * body.AgeOn(today) + SexOffset(body.Sex);

    private static decimal SexOffset(Sex sex) => sex switch
    {
        Sex.Female => -161m,
        Sex.Male => 5m,
        _ => throw new ArgumentOutOfRangeException(nameof(sex), sex, "Unknown sex.")
    };

    internal static int MinimumCalories(Sex sex) => sex switch
    {
        Sex.Female => 1200,
        Sex.Male => 1500,
        _ => throw new ArgumentOutOfRangeException(nameof(sex), sex, "Unknown sex.")
    };

    private static decimal ActivityFactor(ActivityLevel activity) => activity switch
    {
        ActivityLevel.Sedentary => 1.2m,
        ActivityLevel.Light => 1.375m,
        ActivityLevel.Moderate => 1.55m,
        ActivityLevel.Intense => 1.725m,
        _ => throw new ArgumentOutOfRangeException(nameof(activity), activity, "Unknown activity level.")
    };

    private static decimal GoalFactor(Goal goal) => goal switch
    {
        Goal.LoseWeight => 0.8m,
        Goal.MaintainWeight or Goal.EatBetter => 1m,
        Goal.GainMuscle => 1.1m,
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal, "Unknown goal.")
    };
}
