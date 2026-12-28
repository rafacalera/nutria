using System.Text.Json;
using Nutria.Adapters.Ai;
using Nutria.Application.Commons;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Profiles;

namespace Nutria.Adapters.Plans;

public class DayComposer(AiTask task) : IDayComposer
{
    private static readonly JsonElement Schema = JsonSchemas.Parse(
        $$"""
        {
          "type": "object",
          "properties": {
            "meals": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "slot": { "type": "string", "enum": ["{{string.Join("\", \"", Enum.GetNames<MealSlot>())}}"] },
                  "items": { "type": "array", "items": {{JsonSchemas.FoodItem}} }
                },
                "required": ["slot", "items"],
                "additionalProperties": false
              }
            }
          },
          "required": ["meals"],
          "additionalProperties": false
        }
        """);

    public async Task<AiAnswer<IReadOnlyList<DraftMeal>>> ComposeAsync(
        DayRequest request, CancellationToken cancellationToken)
    {
        var (day, source) = await task.AskAsync<Day>(Describe(request), Schema, cancellationToken);

        return new AiAnswer<IReadOnlyList<DraftMeal>>(day?.Meals, source);
    }

    private static string Describe(DayRequest request)
    {
        var targets = request.Targets;
        var meals = string.Join(
            '\n', targets.Meals.Select(meal => $"- {meal.Slot}: {Range(meal.Calories, 0.15m)} kcal"));

        return
            $"""
            Goal: {request.Goal}
            Restrictions: {PromptText.Describe(request.Restrictions)}

            Day totals:
            - {Range(targets.Calories, 0.05m, request.MinimumCalories)} kcal, as close as possible to {targets.Calories}
            - protein {Range(targets.Macros.ProteinG, 0.10m)} g
            - carbs {Range(targets.Macros.CarbsG, 0.15m)} g
            - fat {Range(targets.Macros.FatG, 0.15m)} g

            Meals:
            {meals}

            Food list (code | name | group | values per measure, P = protein, C = carbs, F = fat, in g):
            {PromptText.DescribeFoods(request.Foods)}
            {DescribePreviousAttempt(request.PreviousAttempt)}
            """;
    }

    private static string DescribePreviousAttempt(FailedDraft? previous) => previous is null
        ? string.Empty
        : $"""

           Your previous answer was refused:
           {JsonSerializer.Serialize(previous.Meals.Select(meal => new { Slot = $"{meal.Slot}", meal.Items }))}
           Problems found:
           - {string.Join("\n- ", previous.Problems)}
           Fix these problems.
           """;

    private static string Range(int target, decimal tolerance, int minimum = 0) =>
        $"{Math.Max(minimum, Math.Ceiling(target * (1 - tolerance))):0} to {Math.Floor(target * (1 + tolerance)):0}";

    private record Day(IReadOnlyList<DraftMeal> Meals);
}
