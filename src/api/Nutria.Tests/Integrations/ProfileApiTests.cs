using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Nutria.Tests.Integrations;

public class ProfileApiTests
{
    private const string NameRejectedByPostgres = "Ana\0Souza";

    private static readonly CancellationToken Cancellation = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_back_a_saved_profile_with_its_targets()
    {
        await using var api = new ApiFactory();
        var client = await CreateClientWithConsentAsync(api);

        var created = await client.PostAsJsonAsync("/api/profiles", ProfileRequest(), Cancellation);

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var current = (await client.GetFromJsonAsync<JsonNode>("/api/profiles/current", Cancellation))!;
        Assert.True(JsonNode.DeepEquals(await created.Content.ReadFromJsonAsync<JsonNode>(Cancellation), current));
        Assert.Equal("Female", (string?)current["body"]!["sex"]);
        Assert.Equal("1992-05-10", (string?)current["body"]!["birthDate"]);
        Assert.Equal(["Lactose", "Eggs"], current["restrictions"]!.AsArray().Select(item => (string?)item));
        Assert.Equal(1600, (int?)current["targets"]!["calories"]);
        Assert.Null(current["planBlock"]);
    }

    [Fact]
    public async Task Uses_the_latest_profile_as_the_current_one()
    {
        await using var api = new ApiFactory();
        var client = await CreateClientWithConsentAsync(api);
        await client.PostAsJsonAsync("/api/profiles", ProfileRequest(), Cancellation);
        api.Clock.Advance(TimeSpan.FromDays(7));
        var lighter = ProfileRequest();
        lighter["body"]!["weightKg"] = 70;

        var latest = await client.PostAsJsonAsync("/api/profiles", lighter, Cancellation);

        Assert.Equal(HttpStatusCode.OK, latest.StatusCode);
        var current = (await client.GetFromJsonAsync<JsonNode>("/api/profiles/current", Cancellation))!;
        Assert.Equal(70, (decimal?)current["body"]!["weightKg"]);
    }

    [Fact]
    public async Task Previews_the_targets_without_saving_anything()
    {
        await using var api = new ApiFactory();
        var client = api.CreateClient();

        var response = await client.PostAsJsonAsync("/api/profiles/preview", ProfileRequest(), Cancellation);

        var preview = (await response.Content.ReadFromJsonAsync<JsonNode>(Cancellation))!;
        Assert.Equal(1600, (int?)preview["targets"]!["calories"]);
        Assert.Equal(
            HttpStatusCode.NotFound, (await client.GetAsync("/api/profiles/current", Cancellation)).StatusCode);
    }

    [Fact]
    public async Task Returns_404_before_the_first_profile()
    {
        await using var api = new ApiFactory();

        var response = await api.CreateClient().GetAsync("/api/profiles/current", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Refuses_a_profile_without_consent()
    {
        await using var api = new ApiFactory();

        var response = await api.CreateClient().PostAsJsonAsync("/api/profiles", ProfileRequest(), Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonNode>(Cancellation);
        Assert.Equal("Accept the use of health data before saving a profile.", (string?)problem!["detail"]);
    }

    [Theory]
    [InlineData("sex")]
    [InlineData("birthDate")]
    [InlineData("heightCm")]
    [InlineData("weightKg")]
    [InlineData("goal")]
    [InlineData("activity")]
    public async Task Refuses_a_body_with_a_missing_field(string field)
    {
        await using var api = new ApiFactory();
        var client = await CreateClientWithConsentAsync(api);
        var request = ProfileRequest();
        request["body"]!.AsObject().Remove(field);

        var response = await client.PostAsJsonAsync("/api/profiles", request, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Explains_an_invalid_value()
    {
        await using var api = new ApiFactory();
        var client = await CreateClientWithConsentAsync(api);
        var request = ProfileRequest();
        request["body"]!["heightCm"] = 0;

        var response = await client.PostAsJsonAsync("/api/profiles", request, Cancellation);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonNode>(Cancellation);
        Assert.Equal("Height must be between 50 and 300 cm.", (string?)problem!["detail"]);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Requires_login_in_every_environment(string environment)
    {
        await using var api = new ApiFactory(environment, isSignedIn: false);

        var response = await api.CreateClient().GetAsync("/api/profiles/current", Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Hides_the_details_of_an_unexpected_error()
    {
        await using var api = new ApiFactory(userName: NameRejectedByPostgres);

        var response = await api.CreateClient().PostAsJsonAsync(
            "/api/users/me/consents", new { textVersion = "1" }, Cancellation);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<JsonNode>(Cancellation))!.AsObject();
        Assert.False(problem.ContainsKey("detail"));
        Assert.False(problem.ContainsKey("exception"));
    }

    private static async Task<HttpClient> CreateClientWithConsentAsync(ApiFactory api)
    {
        var client = api.CreateClient();
        var response = await client.PostAsJsonAsync("/api/users/me/consents", new { textVersion = "1" }, Cancellation);
        response.EnsureSuccessStatusCode();
        return client;
    }

    private static JsonObject ProfileRequest() => new()
    {
        ["body"] = new JsonObject
        {
            ["sex"] = "Female",
            ["birthDate"] = "1992-05-10",
            ["heightCm"] = 168,
            ["weightKg"] = 74,
            ["goal"] = "LoseWeight",
            ["activity"] = "Light"
        },
        ["restrictions"] = new JsonArray("Lactose", "Eggs"),
        ["mealsPerDay"] = 4
    };

    [Fact]
    public async Task Keeps_personal_data_out_of_the_logs_when_a_write_fails()
    {
        await using var api = new ApiFactory(userName: NameRejectedByPostgres);

        var response = await api.CreateClient().PostAsJsonAsync(
            "/api/users/me/consents", new { textVersion = "1" }, Cancellation);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains(api.Logs.Entries, entry => entry.Contains("Request POST /api/users/me/consents failed."));
        Assert.DoesNotContain(api.Logs.Entries, entry => entry.Contains("ana@example.com"));
    }

    [Fact]
    public async Task Describes_refusals_outside_development_too()
    {
        await using var api = new ApiFactory(environment: "Production");

        var response = await api.CreateClient().GetAsync("/api/profiles/current", Cancellation);

        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
