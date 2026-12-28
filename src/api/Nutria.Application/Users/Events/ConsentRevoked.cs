using Nutria.Application.Commons.Events;

namespace Nutria.Application.Users.Events;

public record ConsentRevoked(Guid EntityId, string TextVersion, DateTimeOffset Timestamp)
    : Event(EntityId, UserId: EntityId, Timestamp);
