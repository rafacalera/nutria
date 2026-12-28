using Nutria.Application.Commons.Commands;
using Nutria.Application.Plans.Outputs;

namespace Nutria.Application.Plans.EditMeal;

public record EditPlanMealCommand(Guid MealId, string Name, TimeOnly Time, Guid UserId) : Command<PlanOutput>(UserId);
