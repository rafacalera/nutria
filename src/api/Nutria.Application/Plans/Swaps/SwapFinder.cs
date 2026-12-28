using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Foods;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Ports;

namespace Nutria.Application.Plans.Swaps;

public class SwapFinder(DietReader dietReader, ISwapSuggester suggester)
{
    private const int MaximumAttempts = 3;
    private const int MaximumOptions = 3;

    public async Task<IReadOnlyList<SwapOption>> FindAsync(
        Guid userId,
        FoodPortion original,
        string mealName,
        IReadOnlyList<FoodPortion> mealPortions,
        CancellationToken cancellationToken)
    {
        var diet = await dietReader.ReadAsync(userId, cancellationToken);
        var request = new SwapRequest(original, mealName, mealPortions, diet.AllowedFoods);

        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            var answer = await suggester.SuggestAsync(request, cancellationToken);
            var options = KeepValid(original, answer.Value ?? [], diet.AllowedFoods);
            if (options.Count > 0)
                return options;
        }

        throw new UnavailableException("We could not find a good swap for this item. Try again.");
    }

    private static List<SwapOption> KeepValid(
        FoodPortion original, IReadOnlyList<DraftItem> candidates, IReadOnlyList<Food> allowedFoods)
    {
        var options = new List<SwapOption>();

        foreach (var candidate in candidates.DistinctBy(candidate => candidate.FoodCode))
        {
            try
            {
                options.Add(SwapCheck.Run(original, candidate, allowedFoods));
            }
            catch (EntityException)
            {
                continue;
            }
        }

        return [.. options.Take(MaximumOptions)];
    }
}
