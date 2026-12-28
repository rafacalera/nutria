using Nutria.Application.Commons.Ports;

namespace Nutria.Application.Plans.Ports;

public interface IPlanRepository : IRepository<Plan>
{
    Task<Plan?> GetProposalAsync(Guid userId, CancellationToken cancellationToken);

    Task<Plan?> GetActiveAsync(Guid userId, CancellationToken cancellationToken);

    Task<Plan?> GetValidOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);
}
