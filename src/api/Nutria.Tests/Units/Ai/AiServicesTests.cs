using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nutria.Adapters;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Ai;

public class AiServicesTests
{
    [Theory]
    [InlineData("https://openai.test/v1")]
    [InlineData("https://openai.test/v1/")]
    public async Task Calls_the_configured_address_with_the_key(string baseUrl)
    {
        var openAi = FakeOpenAi.Answering("""{"meals":[]}""");
        await using var services = CreateServices(openAi, baseUrl);

        await services.GetRequiredService<IDayComposer>().ComposeAsync(
            new DayRequest(Goal.LoseWeight, [], TestPlans.Targets, MinimumCalories: 1200, [], PreviousAttempt: null),
            TestContext.Current.CancellationToken);

        Assert.Equal("POST /v1/agents/sessions", openAi.Requests[0]);
        Assert.Equal("Bearer test-key", $"{openAi.Headers!.Authorization}");
        Assert.Equal(["agents=v1"], openAi.Headers.GetValues("OpenAI-Beta"));
    }

    private static ServiceProvider CreateServices(FakeOpenAi openAi, string baseUrl)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Nutria"] = "Host=unused",
                ["OPENAI_API_KEY"] = "test-key",
                ["OPENAI_BASE_URL"] = baseUrl,
                ["Ai:Plan:AgentId"] = FakeOpenAi.AgentId,
                ["Ai:Plan:TimeoutSeconds"] = "30"
            })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddPorts(configuration)
            .ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => openAi))
            .BuildServiceProvider();
    }
}
