using Nutria.Application.Commons;
using Nutria.Application.Plans.Generate;

namespace Nutria.Application.Plans.Ports;

public interface IDayComposer
{
    Task<AiAnswer<IReadOnlyList<DraftMeal>>> ComposeAsync(DayRequest request, CancellationToken cancellationToken);
}
