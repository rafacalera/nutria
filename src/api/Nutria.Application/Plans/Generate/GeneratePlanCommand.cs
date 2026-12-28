using Nutria.Application.Commons.Commands;
using Nutria.Application.Plans.Outputs;

namespace Nutria.Application.Plans.Generate;

public record GeneratePlanCommand(Guid UserId) : Command<PlanOutput>(UserId);
