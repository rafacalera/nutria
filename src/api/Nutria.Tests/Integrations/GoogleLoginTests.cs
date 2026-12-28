using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Web;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Nutria.Tests.Integrations;

public class GoogleLoginTests
{
    private static readonly CancellationToken Cancellation = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Signs_in_a_verified_email_and_signs_out()
    {
        await using var api = new ApiFactory(isSignedIn: false);
        api.Google.Email = "ana@example.com";
        var client = CreateClient(api);

        var callback = await SignInAsync(client);

        Assert.Equal("/", callback.Headers.Location?.OriginalString);
        var me = (await client.GetFromJsonAsync<JsonNode>("/api/users/me", Cancellation))!;
        Assert.Equal(("Ana", "ana@example.com"), ((string?)me["name"], (string?)me["email"]));

        await client.PostAsync("/api/auth/logout", null, Cancellation);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me", Cancellation)).StatusCode);
    }

    [Fact]
    public async Task Refuses_an_unverified_email()
    {
        await using var api = new ApiFactory(isSignedIn: false);
        (api.Google.Email, api.Google.IsVerified) = ("ana@example.com", false);
        var client = CreateClient(api);

        var callback = await SignInAsync(client);

        Assert.Equal("/login?error=not-verified", callback.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me", Cancellation)).StatusCode);
    }

    [Fact]
    public async Task Keeps_the_session_after_a_restart()
    {
        await using var before = new ApiFactory(isSignedIn: false);
        before.Google.Email = "ana@example.com";
        var callback = await SignInAsync(CreateClient(before));
        var cookie = callback.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("nutria=")).Split(';')[0];
        await using var after = new ApiFactory(isSignedIn: false);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me") { Headers = { { "Cookie", cookie } } };

        var response = await after
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"), HandleCookies = false
            })
            .SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static HttpClient CreateClient(ApiFactory api)
    {
        // The HTTP client drops expired cookies by the system clock, so the API has to agree with it.
        api.Clock.Advance(DateTimeOffset.UtcNow - api.Clock.GetUtcNow());

        return api.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
            });
    }

    private static async Task<HttpResponseMessage> SignInAsync(HttpClient client)
    {
        var challenge = await client.GetAsync("/api/auth/login", Cancellation);
        Assert.Equal("accounts.google.com", challenge.Headers.Location?.Host);
        var state = HttpUtility.ParseQueryString(challenge.Headers.Location!.Query)["state"];

        return await client.GetAsync($"/api/auth/google?code=any&state={Uri.EscapeDataString(state!)}", Cancellation);
    }
}
