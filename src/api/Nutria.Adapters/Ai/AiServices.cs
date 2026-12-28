using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nutria.Adapters.Chats;
using Nutria.Adapters.Plans;
using Nutria.Application.Chats.Ports;
using Nutria.Application.Plans.Ports;

namespace Nutria.Adapters.Ai;

internal static class AiServices
{
    public static IServiceCollection AddAi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient<AgentSessions>(http =>
        {
            var baseUrl = configuration.GetValue("OPENAI_BASE_URL", "https://api.openai.com/v1");
            http.BaseAddress = new Uri($"{baseUrl.TrimEnd('/')}/");
            http.Timeout = Timeout.InfiniteTimeSpan;
            http.DefaultRequestHeaders.Add("OpenAI-Beta", "agents=v1");
            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", configuration["OPENAI_API_KEY"]);
        });

        return services
            .AddTransient<IDayComposer>(provider => new DayComposer(CreateTask(provider, configuration, "Plan")))
            .AddTransient<ISwapSuggester>(provider => new SwapSuggester(CreateTask(provider, configuration, "Swap")))
            .AddTransient<IChatResponder>(provider => new ChatResponder(CreateTask(provider, configuration, "Chat")));
    }

    private static AiTask CreateTask(IServiceProvider provider, IConfiguration configuration, string name) => new(
        provider.GetRequiredService<AgentSessions>(),
        configuration.GetRequiredSection($"Ai:{name}").Get<AiTaskOptions>()!);
}
