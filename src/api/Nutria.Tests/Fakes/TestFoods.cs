using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Tests.Fakes;

public static class TestFoods
{
    public static readonly Food Rice = Create(
        "white-rice", "White rice, cooked", FoodGroup.Grain, new NutritionPer100(128, 2.5m, 28.1m, 0.2m), ("tablespoon", 25));

    public static readonly Food Chicken = Create(
        "grilled-chicken-breast", "Chicken breast, grilled", FoodGroup.Meat, new NutritionPer100(159, 32, 0, 2.5m),
        ("medium fillet", 120), Restriction.Meat);

    public static readonly Food Yogurt = Create(
        "plain-yogurt", "Plain yogurt", FoodGroup.Dairy, new NutritionPer100(51, 4.1m, 1.9m, 3), ("small pot", 170),
        Restriction.Lactose);

    /// <summary>100 kcal per unit with the macro split of a 2,000 kcal target, so quantities map directly to calories.</summary>
    public static readonly Food Balanced = Create(
        "balanced", "Balanced ration", FoodGroup.Grain, new NutritionPer100(100, 6, 12, 3.1m), ("unit", 100));

    public static readonly Food OliveOil = Create(
        "olive-oil", "Extra virgin olive oil", FoodGroup.Fat, new NutritionPer100(884, 0, 0, 100), ("teaspoon", 4));

    public static readonly Food Pasta = Create(
        "dry-pasta", "Dry pasta, weighed raw", FoodGroup.Grain, new NutritionPer100(371, 10, 77.9m, 1.3m), ("handful", 80),
        Restriction.Gluten);

    public static readonly IReadOnlyList<Food> All = [Rice, Chicken, Yogurt, Balanced];

    private static Food Create(
        string code, string name, FoodGroup group, NutritionPer100 per100, (string Name, decimal Amount) measure,
        params Restriction[] allergens) => new(
        code, name, group, FoodUnit.Gram, per100, allergens,
        [new HouseholdMeasure(measure.Name, measure.Name + "s", measure.Amount)], TacoNumber: 1, SeedVersion: 1);
}
