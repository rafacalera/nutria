using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Nutria.Application.Chats.Send;
using Nutria.Application.Plans.Generate;

namespace Nutria.Tests.Integrations;

public class JourneyTests
{
    private static readonly CancellationToken Cancellation = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Goes_from_profile_to_a_logged_day_and_a_new_plan_version()
    {
        await using var api = new ApiFactory();
        var client = await StartAsync(api);
        var proposal = await SendAsync(client, HttpMethod.Post, "plans/proposal");
        var breakfast = proposal["meals"]![0]!;
        proposal = await SendAsync(
            client, HttpMethod.Put, $"plans/proposal/meals/{breakfast["id"]}",
            new { name = "Early breakfast", time = "06:45:00" });
        Assert.Equal("Early breakfast", (string?)proposal["meals"]![0]!["name"]);
        await SendAsync(client, HttpMethod.Post, "plans/proposal/confirm");

        var firstDay = await SendAsync(client, HttpMethod.Post, "days/today/open");
        Assert.Equal("2026-12-28", (string?)firstDay["date"]);
        Assert.Equal("06:45:00", (string?)firstDay["meals"]![0]!["time"]);
        var done = await SendAsync(
            client, HttpMethod.Put, $"days/2026-12-28/meals/{firstDay["meals"]![1]!["id"]}/status", new { status = "Done" });
        var lunchCalories = (int?)done["meals"]![1]!["nutrition"]!["calories"];
        Assert.Equal(lunchCalories, (int?)done["eaten"]!["calories"]);
        await SendAsync(client, HttpMethod.Post, "days/2026-12-28/water", new { ml = 200 });
        await SendAsync(client, HttpMethod.Post, "days/2026-12-28/water", new { ml = 200 });
        await SendAsync(client, HttpMethod.Delete, "days/2026-12-28/water/last");
        var withCake = await SendAsync(client, HttpMethod.Post, "days/2026-12-28/meals", new
        {
            name = "Office cake",
            time = "15:00:00",
            items = new[] { new { foodCode = "corn-cake", measure = "slice", quantity = 1 } }
        });
        Assert.Equal((lunchCalories + 187, 200), ((int?)withCake["eaten"]!["calories"], (int?)withCake["waterMl"]));

        api.Clock.Advance(TimeSpan.FromDays(1));
        var secondDay = await SendAsync(client, HttpMethod.Post, "days/today/open");
        var rice = secondDay["meals"]![0]!["items"]![0]!;
        var riceUrl = $"days/2026-12-29/items/{rice["id"]}";
        var riceCalories = (int)rice["portion"]!["nutrition"]!["calories"]!;
        var slices = Math.Round(riceCalories / 103m, 1);
        api.Ai.Swaps[0] = [new DraftItem("polenta", "slice", slices)];
        var option = (await SendAsync(client, HttpMethod.Post, $"{riceUrl}/suggestions"))[0]!;
        Assert.Equal("polenta", (string?)option["portion"]!["foodCode"]);
        Assert.InRange((int)option["caloriesDifference"]!, -10, 10);
        var swapped = await SendAsync(client, HttpMethod.Post, $"{riceUrl}/swap", new
        {
            replacement = new { foodCode = "polenta", measure = "slice", quantity = slices },
            scope = "Plan"
        });
        Assert.Equal("polenta", (string?)swapped["meals"]![0]!["items"]![0]!["portion"]!["foodCode"]);

        api.Clock.Advance(TimeSpan.FromDays(1));
        var thirdDay = await SendAsync(client, HttpMethod.Post, "days/today/open");
        Assert.Equal("polenta", (string?)thirdDay["meals"]![0]!["items"]![0]!["portion"]!["foodCode"]);
        var reopened = await SendAsync(client, HttpMethod.Post, "days/2026-12-28/open");
        Assert.Equal("white-rice", (string?)reopened["meals"]![0]!["items"]![0]!["portion"]!["foodCode"]);
        var history = await client.GetFromJsonAsync<JsonArray>("/api/days", Cancellation);
        Assert.Equal(
            ["2026-12-30", "2026-12-29", "2026-12-28"], history!.Select(day => (string?)day!["date"]));
    }

    [Fact]
    public async Task Opens_a_missed_day_from_the_version_that_was_valid_then()
    {
        await using var api = new ApiFactory();
        var client = await StartWithActivePlanAsync(api);
        api.Clock.Advance(TimeSpan.FromDays(3));
        var today = await SendAsync(client, HttpMethod.Post, "days/today/open");
        await SendAsync(
            client, HttpMethod.Put, $"days/2026-12-31/meals/{today["meals"]![0]!["id"]}",
            new { name = "Renamed", time = "07:30:00" });

        var missed = await SendAsync(client, HttpMethod.Post, "days/2026-12-30/open");

        Assert.Equal("Breakfast", (string?)missed["meals"]![0]!["name"]);
    }

    [Fact]
    public async Task Opens_the_same_day_once_when_requested_in_parallel()
    {
        await using var api = new ApiFactory();
        var client = await StartWithActivePlanAsync(api);

        var days = await Task.WhenAll(
            Enumerable.Range(0, 6).Select(_ => SendAsync(client, HttpMethod.Post, "days/today/open")));

        Assert.Single(days.Select(day => (string?)day["meals"]![0]!["id"]).Distinct());
        Assert.Single((await client.GetFromJsonAsync<JsonArray>("/api/days", Cancellation))!);
    }

    [Fact]
    public async Task Never_loses_a_parallel_change_silently()
    {
        await using var api = new ApiFactory();
        var client = await StartWithActivePlanAsync(api);
        await SendAsync(client, HttpMethod.Post, "days/today/open");

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            client.PostAsJsonAsync("/api/days/2026-12-28/water", new { ml = 100 }, Cancellation)));

        var saved = responses.Count(response => response.StatusCode == HttpStatusCode.OK);
        Assert.Equal(6 - saved, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        var day = await SendAsync(client, HttpMethod.Post, "days/today/open");
        Assert.Equal(saved * 100, (int?)day["waterMl"]);
    }

    [Fact]
    public async Task Keeps_the_chat_and_its_suggested_swap()
    {
        await using var api = new ApiFactory();
        var client = await StartWithActivePlanAsync(api);
        var day = await SendAsync(client, HttpMethod.Post, "days/today/open");
        var calories = (decimal)day["meals"]![0]!["items"]![0]!["portion"]!["nutrition"]!["calories"]!;
        api.Ai.Replies[0] = new ChatReply(
            ChatTopic.Plan, "Polenta works.",
            new ChatSwap(1, new DraftItem("polenta", "slice", Math.Round(calories / 103m, 1))));

        await SendAsync(client, HttpMethod.Post, "chat/messages", new { text = "No rice today", subject = "Day" });

        var messages = (await client.GetFromJsonAsync<JsonArray>("/api/chat/messages", Cancellation))!;
        Assert.Equal(["No rice today", "Polenta works."], messages.Select(message => (string?)message!["text"]));
        Assert.Equal("polenta", (string?)messages[1]!["suggestedSwap"]!["replacement"]!["foodCode"]);
    }

    [Fact]
    public async Task Never_sends_personal_data_to_the_ai()
    {
        await using var api = new ApiFactory(userName: "Ana Souza");
        await StartWithActivePlanAsync(api);

        var sent = System.Text.Json.JsonSerializer.Serialize(api.Ai.DayRequests);

        Assert.DoesNotContain("Ana Souza", sent);
        Assert.DoesNotContain("ana@example.com", sent);
    }

    [Fact]
    public async Task Deletes_everything_about_the_user()
    {
        await using var api = new ApiFactory();
        var client = await StartWithActivePlanAsync(api);
        await SendAsync(client, HttpMethod.Post, "days/today/open");
        await SendAsync(client, HttpMethod.Post, "chat/messages", new { text = "Hi", subject = "Day" });
        await using var other = new ApiFactory();
        var otherClient = await StartWithActivePlanAsync(other);

        var response = await client.DeleteAsync("/api/users/me", Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var me = (await client.GetFromJsonAsync<JsonNode>("/api/users/me", Cancellation))!;
        Assert.False((bool)me["hasConsent"]!);
        Assert.Empty((await client.GetFromJsonAsync<JsonArray>("/api/days", Cancellation))!);
        Assert.Empty((await client.GetFromJsonAsync<JsonArray>("/api/chat/messages", Cancellation))!);
        Assert.Equal(
            HttpStatusCode.NotFound, (await client.GetAsync("/api/profiles/current", Cancellation)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsync("/api/days/today/open", null, Cancellation)).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await otherClient.PostAsync("/api/days/today/open", null, Cancellation)).StatusCode);
    }

    [Fact]
    public async Task Answers_503_when_the_ai_cannot_build_a_plan()
    {
        await using var api = new ApiFactory();
        var client = await StartAsync(api);
        api.Ai.Days[0] = _ => null;

        var response = await client.PostAsync("/api/plans/proposal", null, Cancellation);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    private static async Task<HttpClient> StartWithActivePlanAsync(ApiFactory api)
    {
        var client = await StartAsync(api);
        await SendAsync(client, HttpMethod.Post, "plans/proposal");
        await SendAsync(client, HttpMethod.Post, "plans/proposal/confirm");

        return client;
    }

    private static async Task<HttpClient> StartAsync(ApiFactory api)
    {
        var client = api.CreateClient();
        await SendAsync(client, HttpMethod.Post, "users/me/consents", new { textVersion = "1" });
        await SendAsync(client, HttpMethod.Post, "profiles", new
        {
            body = new
            {
                sex = "Female",
                birthDate = "1992-05-10",
                heightCm = 168,
                weightKg = 74,
                goal = "LoseWeight",
                activity = "Light"
            },
            restrictions = new[] { "Lactose" },
            mealsPerDay = 4
        });

        return client;
    }

    private static async Task<JsonNode> SendAsync(
        HttpClient client, HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, $"/api/{path}");
        if (body is not null)
            request.Content = JsonContent.Create(body);

        var response = await client.SendAsync(request, Cancellation);
        var content = await response.Content.ReadAsStringAsync(Cancellation);
        Assert.True(response.IsSuccessStatusCode, $"{method} {path}: {(int)response.StatusCode} {content}");

        return JsonNode.Parse(content)!;
    }
}
