using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Application.Plans.Generate;

public record DayRequest(
    Goal Goal,
    IReadOnlyList<Restriction> Restrictions,
    Targets Targets,
    int MinimumCalories,
    IReadOnlyList<Food> Foods,
    FailedDraft? PreviousAttempt);
