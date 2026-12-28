using System.Text.Json;
using Nutria.Adapters.Ai;
using Nutria.Application.Commons;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Adapters.Plans;

public class SwapSuggester(AiTask task) : ISwapSuggester
{
    private static readonly JsonElement Schema = JsonSchemas.Parse(
        $$"""
        {
          "type": "object",
          "properties": { "options": { "type": "array", "items": {{JsonSchemas.FoodItem}} } },
          "required": ["options"],
          "additionalProperties": false
        }
        """);

    public async Task<AiAnswer<IReadOnlyList<DraftItem>>> SuggestAsync(
        SwapRequest request, CancellationToken cancellationToken)
    {
        var (suggestions, source) = await task.AskAsync<Suggestions>(Describe(request), Schema, cancellationToken);

        return new AiAnswer<IReadOnlyList<DraftItem>>(suggestions?.Options, source);
    }

    private static string Describe(SwapRequest request) =>
        $"""
        Meal: {request.MealName}
        Items in the meal:
        - {string.Join("\n- ", request.MealPortions.Select(PromptText.Describe))}

        Replace this item: {PromptText.Describe(request.Original)}

        Food list (code | name | group | values per measure, P = protein, C = carbs, F = fat, in g):
        {PromptText.DescribeFoods(request.Foods)}
        """;

    private record Suggestions(IReadOnlyList<DraftItem> Options);
}
