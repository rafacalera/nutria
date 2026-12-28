using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Nutria.Tests.Fakes;

public class SignedInUserOptions : AuthenticationSchemeOptions
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
}

/// <summary>Signs in one user per API, so that only the login tests go through Google.</summary>
public class SignedInUser(IOptionsMonitor<SignedInUserOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<SignedInUserOptions>(options, logger, encoder)
{
    public const string SchemeName = "SignedInUser";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, Options.Id.ToString()),
                new Claim(ClaimTypes.Name, Options.Name),
                new Claim(ClaimTypes.Email, "ana@example.com")
            ],
            SchemeName);

        return Task.FromResult(
            AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
