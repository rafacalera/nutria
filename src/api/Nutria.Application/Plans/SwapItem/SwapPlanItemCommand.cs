using Nutria.Application.Commons.Commands;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Outputs;

namespace Nutria.Application.Plans.SwapItem;

public record SwapPlanItemCommand(Guid ItemId, DraftItem Replacement, Guid UserId) : Command<PlanOutput>(UserId);
