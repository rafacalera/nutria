using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nutria.Application.Chats.Ports;
using Nutria.Application.Plans.Ports;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Integrations;

public class ApiFactory(string environment = "Development", string userName = "Ana", bool isSignedIn = true)
    : WebApplicationFactory<Program>
{
    private const string TestDatabase =
        "Host=127.0.0.1;Port=5433;Database=nutria_tests;Username=nutria;Password=nutria";

    public RecordingLoggerProvider Logs { get; } = new();

    public FakeGoogle Google { get; } = new();

    public ScriptedAi Ai { get; } = new();

    public FixedTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:Nutria", TestDatabase);
        builder.UseSetting("Login:GoogleClientId", "test-client");
        builder.UseSetting("Login:GoogleClientSecret", "test-secret");
        builder.ConfigureLogging(logging => logging.ClearProviders().AddProvider(Logs));
        builder.ConfigureTestServices(services =>
        {
            services
                .AddSingleton<TimeProvider>(Clock)
                .PostConfigure<GoogleOptions>(
                    GoogleDefaults.AuthenticationScheme, options => options.Backchannel = new HttpClient(Google))
                .AddSingleton<IDayComposer>(Ai)
                .AddSingleton<ISwapSuggester>(Ai)
                .AddSingleton<IChatResponder>(Ai);

            if (isSignedIn)
                services
                    .AddAuthentication(SignedInUser.SchemeName)
                    .AddScheme<SignedInUserOptions, SignedInUser>(
                        SignedInUser.SchemeName, options => options.Name = userName);
        });
    }
}
