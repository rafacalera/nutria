using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Plans.Ports;

public static class PlanRepositoryExtensions
{
    public static async Task<Plan> RequireProposalAsync(
        this IPlanRepository plans, Guid userId, CancellationToken cancellationToken) =>
        await plans.GetProposalAsync(userId, cancellationToken) ??
        throw new NotFoundException("There is no proposal to review.");
}
