using Nutria.Application.Commons.Commands;
using Nutria.Application.Plans.Outputs;

namespace Nutria.Application.Plans.Confirm;

public record ConfirmPlanCommand(Guid UserId) : Command<PlanOutput>(UserId);
