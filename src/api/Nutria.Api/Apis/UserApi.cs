using Nutria.Api.Authentication;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Users;
using Nutria.Application.Users.AcceptConsent;
using Nutria.Application.Users.DeleteData;
using Nutria.Application.Users.Ports;

namespace Nutria.Api.Apis;

public static class UserApi
{
    public static IEndpointRouteBuilder MapUserApi(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("users/me", GetAsync);
        routes.MapDelete("users/me", DeleteDataAsync);
        routes.MapPost("users/me/consents", AcceptConsentAsync);

        return routes;
    }

    private static async Task<IResult> GetAsync(
        Principal principal, IUserRepository users, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(principal.UserId, cancellationToken);

        return Results.Ok(new
        {
            principal.Name,
            principal.Email,
            HasConsent = user?.HasCurrentConsent() ?? false,
            ConsentTextVersion = Consent.CurrentTextVersion
        });
    }

    private static async Task<IResult> DeleteDataAsync(
        Principal principal, ISender sender, CancellationToken cancellationToken)
    {
        await sender.SendAsync(new DeleteUserDataCommand(principal.UserId), cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> AcceptConsentAsync(
        AcceptConsentRequest request, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(
            new AcceptConsentCommand(request.TextVersion, principal.Name, principal.Email, principal.UserId),
            cancellationToken));

    private record AcceptConsentRequest(string TextVersion);
}
