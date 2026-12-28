namespace Nutria.Application.Commons.Builders;

public abstract class EntityBuilder
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public Guid UserId { get; protected set; }
    public DateTimeOffset Timestamp { get; protected set; }
}
