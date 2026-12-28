using Nutria.Adapters.Commons;

namespace Nutria.Tests.Units.Commons;

public class LocalTimeProviderTests
{
    [Fact]
    public void Gives_the_local_time_of_the_configured_zone()
    {
        var timeProvider = new LocalTimeProvider(TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"));

        Assert.Equal(TimeSpan.FromHours(-3), timeProvider.GetLocalNow().Offset);
    }
}
