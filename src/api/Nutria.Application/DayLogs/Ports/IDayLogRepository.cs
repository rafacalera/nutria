using Nutria.Application.Commons.Ports;

namespace Nutria.Application.DayLogs.Ports;

public interface IDayLogRepository : IRepository<DayLog>
{
    Task<DayLog?> GetByDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    Task<IReadOnlyList<DayLog>> GetHistoryAsync(Guid userId, int limit, CancellationToken cancellationToken);
}
