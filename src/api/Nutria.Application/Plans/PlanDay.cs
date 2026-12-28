namespace Nutria.Application.Plans;

public record PlanDay(int? WeekPosition, IReadOnlyList<PlanMeal> Meals);
