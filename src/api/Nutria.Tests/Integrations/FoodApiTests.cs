using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Nutria.Tests.Integrations;

public class FoodApiTests
{
    private static readonly CancellationToken Cancellation = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Lists_the_seeded_foods_once_after_repeated_startups()
    {
        await using var first = new ApiFactory();
        first.CreateClient();
        await using var second = new ApiFactory();

        var foods = (await second.CreateClient().GetFromJsonAsync<JsonArray>("/api/foods", Cancellation))!;

        var rice = Assert.Single(foods, food => (string?)food!["code"] == "white-rice")!;
        Assert.Equal(128, (decimal?)rice["per100"]!["calories"]);
        Assert.Equal("tablespoon", (string?)rice["measures"]![0]!["name"]);
    }
}
