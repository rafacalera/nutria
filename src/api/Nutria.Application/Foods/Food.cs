using Nutria.Application.Foods.Exceptions;
using Nutria.Application.Profiles;

namespace Nutria.Application.Foods;

public record Food(
    string Code,
    string Name,
    FoodGroup Group,
    FoodUnit Unit,
    NutritionPer100 Per100,
    IReadOnlyList<Restriction> Allergens,
    IReadOnlyList<HouseholdMeasure> Measures,
    int TacoNumber,
    int SeedVersion,
    bool IsRetired = false)
{
    private const decimal MaximumQuantity = 100;

    public bool Fits(IReadOnlyCollection<Restriction> restrictions) => !Allergens.Any(restrictions.Contains);

    public FoodPortion Serve(string measureName, decimal quantity)
    {
        var measure = Measures.FirstOrDefault(measure => measure.Name == measureName) ??
            throw new FoodException($"{Name} has no measure '{measureName}'.");

        if (quantity is <= 0 or > MaximumQuantity)
            throw new FoodException($"The quantity of {Name} must be above 0 and up to {MaximumQuantity}.");

        var amount = measure.Amount * quantity;

        return new FoodPortion(
            Code,
            Name,
            Group,
            measure.Name,
            quantity > 1 ? measure.Plural : measure.Name,
            quantity,
            amount,
            Unit,
            new Nutrition(
                Scale(Per100.Calories, amount),
                new Macros(Scale(Per100.ProteinG, amount), Scale(Per100.CarbsG, amount), Scale(Per100.FatG, amount))));
    }

    private static int Scale(decimal per100, decimal amount) => (per100 * amount / 100m).ToNearestInt();
}
