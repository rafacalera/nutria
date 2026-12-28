using Nutria.Application.Foods;

namespace Nutria.Application.DayLogs.Outputs;

public record ItemLogOutput(Guid Id, FoodPortion? Planned, FoodPortion Portion, bool Eaten, bool IsInPlan);
