using Nutria.Application.Commons.Builders;
using Nutria.Application.Plans;

namespace Nutria.Application.DayLogs.Builders;

public class DayLogBuilder : EntityBuilder
{
    public required Plan Plan { get; init; }
    public required DateOnly Date { get; init; }

    public static DayLogBuilder Create(Plan plan, DateOnly date, DateTimeOffset timestamp) =>
        new() { Plan = plan, Date = date, UserId = plan.UserId, Timestamp = timestamp };
}
