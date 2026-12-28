using Nutria.Application.Commons.Events;

namespace Nutria.Application.Plans.Events;

public record PlanActivated(Guid EntityId, Guid UserId, DateTimeOffset Timestamp) : Event(EntityId, UserId, Timestamp);
