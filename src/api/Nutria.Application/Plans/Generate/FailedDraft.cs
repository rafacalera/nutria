namespace Nutria.Application.Plans.Generate;

public record FailedDraft(IReadOnlyList<DraftMeal> Meals, IReadOnlyList<string> Problems);
