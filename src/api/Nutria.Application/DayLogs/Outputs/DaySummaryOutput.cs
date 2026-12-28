using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Application.DayLogs.Outputs;

public record DaySummaryOutput(
    DateOnly Date, int TargetCalories, Macros TargetMacros, Nutrition Eaten, int WaterMl, int TargetWaterMl)
{
    public static DaySummaryOutput Create(DayLog day) => new(
        day.Date, day.Targets.Calories, day.Targets.Macros, day.GetEaten(), day.GetWaterMl(), day.Targets.WaterMl);
}
