using Nutria.Api.Authentication;
using Nutria.Application.Commons.Extensions;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Profiles;
using Nutria.Application.Profiles.Builders;
using Nutria.Application.Profiles.Create;
using Nutria.Application.Profiles.Outputs;
using Nutria.Application.Profiles.Ports;
using Nutria.Application.Users.Ports;

namespace Nutria.Api.Apis;

public static class ProfileApi
{
    public static IEndpointRouteBuilder MapProfileApi(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("profiles", CreateAsync);
        routes.MapPost("profiles/preview", Preview);
        routes.MapGet("profiles/current", GetCurrentAsync);

        return routes;
    }

    private static async Task<IResult> CreateAsync(
        CreateProfileRequest request, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(
            new CreateProfileCommand(request.Body, request.Restrictions, request.MealsPerDay, principal.UserId),
            cancellationToken));

    private static IResult Preview(CreateProfileRequest request, Principal principal, TimeProvider timeProvider)
    {
        var unsaved = new Profile(
            ProfileBuilder
                .Create(request.Body)
                .SetRestrictions(request.Restrictions)
                .SetMealsPerDay(request.MealsPerDay)
                .SetUserId(principal.UserId)
                .SetTimestamp(timeProvider.GetUtcNow()));

        return Results.Ok(ProfileOutput.Create(unsaved, hasConsent: true, timeProvider.GetToday()));
    }

    private static async Task<IResult> GetCurrentAsync(
        Principal principal,
        IProfileRepository profiles,
        IUserRepository users,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var profile = await profiles.GetCurrentAsync(principal.UserId, cancellationToken);
        if (profile is null)
            return Results.Problem("No profile yet.", statusCode: StatusCodes.Status404NotFound);

        var user = await users.GetByIdAsync(principal.UserId, cancellationToken);

        return Results.Ok(
            ProfileOutput.Create(profile, user?.HasCurrentConsent() ?? false, timeProvider.GetToday()));
    }

    private record CreateProfileRequest(
        BodyProfile Body, IReadOnlyList<Restriction> Restrictions, int MealsPerDay);
}
