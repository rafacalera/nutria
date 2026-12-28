using Nutria.Application.Commons.Events;

namespace Nutria.Application.Profiles.Events;

public record ProfileCreated(Guid EntityId, Guid UserId, DateTimeOffset Timestamp)
    : Event(EntityId, UserId, Timestamp);
