using Nutria.Application.Commons;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Application.Plans.Ports;

public interface ISwapSuggester
{
    Task<AiAnswer<IReadOnlyList<DraftItem>>> SuggestAsync(SwapRequest request, CancellationToken cancellationToken);
}
