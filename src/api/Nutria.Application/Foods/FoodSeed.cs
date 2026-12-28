namespace Nutria.Application.Foods;

public record FoodSeed(int Version, IReadOnlyList<Food> Foods)
{
    public IReadOnlyList<Food> GetChanges(IReadOnlyList<Food> stored)
    {
        if (stored.Any(food => food.SeedVersion >= Version))
            return [];

        var codes = Foods.Select(food => food.Code).ToHashSet();
        var retired = stored
            .Where(food => !codes.Contains(food.Code))
            .Select(food => food with { IsRetired = true, SeedVersion = Version });

        return [.. Foods, .. retired];
    }
}
