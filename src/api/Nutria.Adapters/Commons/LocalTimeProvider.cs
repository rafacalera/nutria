namespace Nutria.Adapters.Commons;

/// <summary>The container runs in UTC, but "today" has to change at midnight where the users live.</summary>
public class LocalTimeProvider(TimeZoneInfo timeZone) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => timeZone;
}
