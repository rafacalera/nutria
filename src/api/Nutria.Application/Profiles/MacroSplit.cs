namespace Nutria.Application.Profiles;

internal static class MacroSplit
{
    private const decimal CaloriesPerGramOfProteinOrCarbs = 4m;
    private const decimal CaloriesPerGramOfFat = 9m;
    private const decimal MaximumProteinShare = 0.35m;
    private const decimal FatShare = 0.28m;

    public static Macros Calculate(BodyProfile body, int calories)
    {
        var proteinCalories = Math.Min(
            body.WeightKg * ProteinGramsPerKg(body.Goal) * CaloriesPerGramOfProteinOrCarbs,
            calories * MaximumProteinShare);
        var fatCalories = calories * FatShare;
        var carbsCalories = calories - proteinCalories - fatCalories;

        return new Macros(
            ProteinG: (proteinCalories / CaloriesPerGramOfProteinOrCarbs).ToNearestInt(),
            CarbsG: (carbsCalories / CaloriesPerGramOfProteinOrCarbs).ToNearestInt(),
            FatG: (fatCalories / CaloriesPerGramOfFat).ToNearestInt());
    }

    private static decimal ProteinGramsPerKg(Goal goal) => goal switch
    {
        Goal.LoseWeight => 1.6m,
        Goal.MaintainWeight or Goal.EatBetter => 1.2m,
        Goal.GainMuscle => 1.8m,
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal, "Unknown goal.")
    };
}
