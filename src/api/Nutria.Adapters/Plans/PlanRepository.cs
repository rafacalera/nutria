using Marten;
using Nutria.Adapters.Commons;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Ports;

namespace Nutria.Adapters.Plans;

public class PlanRepository(IDocumentSession session) : Repository<Plan>(session), IPlanRepository
{
    public Task<Plan?> GetProposalAsync(Guid userId, CancellationToken cancellationToken) =>
        GetLatestAsync(userId, PlanStatus.Proposal, cancellationToken);

    public Task<Plan?> GetActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        GetLatestAsync(userId, PlanStatus.Active, cancellationToken);

    public Task<Plan?> GetValidOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        Session
            .Query<Plan>()
            .Where(plan =>
                plan.UserId == userId &&
                plan.ValidFrom <= date &&
                (plan.ValidUntil == null || plan.ValidUntil >= date))
            .OrderByDescending(plan => plan.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<Plan?> GetLatestAsync(Guid userId, PlanStatus status, CancellationToken cancellationToken) =>
        Session
            .Query<Plan>()
            .Where(plan => plan.UserId == userId && plan.Status == status)
            .OrderByDescending(plan => plan.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
}
