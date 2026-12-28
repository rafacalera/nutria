using Nutria.Application.Commons.Aggregates;

namespace Nutria.Application.Commons.Ports;

public interface IRepository<TEntity>
    where TEntity : Entity
{
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    void Store(TEntity entity);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
