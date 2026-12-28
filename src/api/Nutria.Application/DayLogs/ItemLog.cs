using Nutria.Application.Foods;

namespace Nutria.Application.DayLogs;

public record ItemLog(Guid Id, Guid? PlanItemId, FoodPortion? Planned, FoodPortion Portion, bool Eaten)
{
    public bool IsInPlan => PlanItemId is not null && Portion == Planned;
}
