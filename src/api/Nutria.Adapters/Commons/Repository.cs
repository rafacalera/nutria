using JasperFx;
using Marten;
using Marten.Exceptions;
using Npgsql;
using Nutria.Application.Commons.Aggregates;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Ports;

namespace Nutria.Adapters.Commons;

public abstract class Repository<TEntity>(IDocumentSession session) : IRepository<TEntity>
    where TEntity : Entity
{
    protected IDocumentSession Session { get; } = session;

    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Session.LoadAsync<TEntity>(id, cancellationToken);

    public void Store(TEntity entity) => Session.Store(entity);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Session.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (IsConflict(exception))
        {
            Session.EjectAllPendingChanges();
            throw new ConflictException("This was changed somewhere else. Reload and try again.", exception);
        }
    }

    private static bool IsConflict(Exception exception) => exception switch
    {
        ConcurrencyException or DocumentAlreadyExistsException => true,
        AggregateException aggregate => aggregate.InnerExceptions.Any(IsConflict),
        PostgresException postgres => postgres.SqlState == PostgresErrorCodes.UniqueViolation,
        _ => exception.InnerException is { } inner && IsConflict(inner)
    };
}
