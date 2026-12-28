using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;

namespace Nutria.Api.Authentication;

public static class GoogleLogin
{
    private const string EmailVerifiedClaim = "email_verified";

    public static AuthenticationBuilder AddGoogleLogin(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(LoginOptions.SectionName);

        return services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(ConfigureCookie)
            .AddGoogle(options =>
            {
                var login = section.Get<LoginOptions>() ?? new LoginOptions();
                options.ClientId = login.GoogleClientId;
                options.ClientSecret = login.GoogleClientSecret;
                options.CallbackPath = "/api/auth/google";
                options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.ClaimActions.MapJsonKey(EmailVerifiedClaim, EmailVerifiedClaim);
                options.Events.OnTicketReceived = AcceptOnlyVerifiedEmails;
                options.Events.OnRemoteFailure = ReportFailure;
            });
    }

    public static Guid CreateUserId(string googleSubject) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"google:{googleSubject}")).AsSpan(0, 16));

    private static void ConfigureCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "nutria";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context => Answer(context, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => Answer(context, StatusCodes.Status403Forbidden);
    }

    private static Task AcceptOnlyVerifiedEmails(TicketReceivedContext context)
    {
        var google = context.Principal!;
        var isVerified = bool.TryParse(google.FindFirstValue(EmailVerifiedClaim), out var verified) && verified;
        if (!isVerified)
            return RedirectToLogin(context, "not-verified");

        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(
                    ClaimTypes.NameIdentifier,
                    CreateUserId(google.FindFirstValue(ClaimTypes.NameIdentifier)!).ToString()),
                new Claim(ClaimTypes.Name, google.FindFirstValue(ClaimTypes.Name) ?? "You"),
                new Claim(ClaimTypes.Email, google.FindFirstValue(ClaimTypes.Email)!)
            ],
            GoogleDefaults.AuthenticationScheme));
        context.Properties!.IsPersistent = true;

        return Task.CompletedTask;
    }

    private static Task ReportFailure(RemoteFailureContext context)
    {
        context.HttpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(GoogleLogin))
            .LogWarning(context.Failure, "The Google login failed.");

        return RedirectToLogin(context, "failed");
    }

    private static Task RedirectToLogin(HandleRequestContext<RemoteAuthenticationOptions> context, string error)
    {
        context.Response.Redirect($"/login?error={error}");
        context.HandleResponse();
        return Task.CompletedTask;
    }

    private static Task Answer(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}
