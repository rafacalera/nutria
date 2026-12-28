using Nutria.Application.Commons.Builders;
using Nutria.Application.Commons.Events;

namespace Nutria.Application.Commons.Aggregates;

public abstract class Entity
{
    private readonly List<Event> _events = [];

    protected Entity()
    {
    }

    protected Entity(EntityBuilder builder)
    {
        Id = builder.Id;
        CreatedBy = builder.UserId;
        CreatedAt = builder.Timestamp;
    }

    public Guid Id { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<Event> GetEvents() => _events;

    protected void RaiseEvent(Event @event) => _events.Add(@event);
}
