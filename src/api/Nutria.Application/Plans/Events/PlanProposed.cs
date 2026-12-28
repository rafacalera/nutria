using Nutria.Application.Commons.Events;

namespace Nutria.Application.Plans.Events;

public record PlanProposed(Guid EntityId, Guid UserId, DateTimeOffset Timestamp) : Event(EntityId, UserId, Timestamp);
