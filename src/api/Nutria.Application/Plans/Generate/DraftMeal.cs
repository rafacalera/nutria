using Nutria.Application.Profiles;

namespace Nutria.Application.Plans.Generate;

public record DraftMeal(MealSlot Slot, IReadOnlyList<DraftItem> Items);
