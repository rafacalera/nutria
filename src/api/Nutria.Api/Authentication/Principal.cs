using System.Security.Claims;

namespace Nutria.Api.Authentication;

public record Principal(Guid UserId, string Name, string Email)
{
    public static ValueTask<Principal> BindAsync(HttpContext context) => ValueTask.FromResult(
        new Principal(
            Guid.Parse(GetClaim(context.User, ClaimTypes.NameIdentifier)),
            GetClaim(context.User, ClaimTypes.Name),
            GetClaim(context.User, ClaimTypes.Email)));

    private static string GetClaim(ClaimsPrincipal user, string type) =>
        user.FindFirstValue(type) ??
        throw new InvalidOperationException($"The signed-in user has no '{type}' claim.");
}
