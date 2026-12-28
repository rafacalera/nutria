namespace Nutria.Application.Commons.Events;

public abstract record Event(Guid EntityId, Guid UserId, DateTimeOffset Timestamp);
