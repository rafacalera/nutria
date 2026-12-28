using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;

namespace Nutria.Api.Apis;

public static class AuthApi
{
    public static IEndpointRouteBuilder MapAuthApi(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("auth/login", LogIn).AllowAnonymous();
        routes.MapPost("auth/logout", LogOut).AllowAnonymous();

        return routes;
    }

    private static IResult LogIn() =>
        Results.Challenge(
            new AuthenticationProperties { RedirectUri = "/" }, [GoogleDefaults.AuthenticationScheme]);

    private static IResult LogOut() =>
        Results.SignOut(authenticationSchemes: [CookieAuthenticationDefaults.AuthenticationScheme]);
}
