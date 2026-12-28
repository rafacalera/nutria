using Nutria.Application.Commons.Events;

namespace Nutria.Application.Users.Events;

public record ConsentAccepted(Guid EntityId, string TextVersion, DateTimeOffset Timestamp)
    : Event(EntityId, UserId: EntityId, Timestamp);
