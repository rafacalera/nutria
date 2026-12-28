using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Application.Plans.Outputs;

public record PlanMealOutput(
    Guid Id, string Name, TimeOnly Time, MealTarget Target, Nutrition Nutrition, IReadOnlyList<PlanItem> Items);
