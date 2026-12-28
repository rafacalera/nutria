using Nutria.Application.Commons.Commands;
using Nutria.Application.Profiles.Outputs;

namespace Nutria.Application.Profiles.Create;

public record CreateProfileCommand(
    BodyProfile Body,
    IReadOnlyList<Restriction> Restrictions,
    int MealsPerDay,
    Guid UserId) : Command<ProfileOutput>(UserId);
