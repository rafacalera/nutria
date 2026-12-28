using Marten;
using Nutria.Adapters.Commons;
using Nutria.Application.DayLogs;
using Nutria.Application.DayLogs.Ports;

namespace Nutria.Adapters.DayLogs;

public class DayLogRepository(IDocumentSession session) : Repository<DayLog>(session), IDayLogRepository
{
    public Task<DayLog?> GetByDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        Session
            .Query<DayLog>()
            .Where(day => day.UserId == userId && day.Date == date)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DayLog>> GetHistoryAsync(
        Guid userId, int limit, CancellationToken cancellationToken) =>
        await Session
            .Query<DayLog>()
            .Where(day => day.UserId == userId)
            .OrderByDescending(day => day.Date)
            .Take(limit)
            .ToListAsync(cancellationToken);
}
