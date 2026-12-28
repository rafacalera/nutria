using System.Text.Json;
using System.Text.Json.Serialization;
using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Adapters.Foods;

public static class FoodSeedFile
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public static FoodSeed Read()
    {
        using var stream = typeof(FoodSeedFile).Assembly.GetManifestResourceStream(typeof(FoodSeedFile), "foods.json")!;
        var file = JsonSerializer.Deserialize<SeedFile>(stream, Options)!;

        return new FoodSeed(
            file.Version,
            [.. file.Foods.Select(food => new Food(
                food.Code, food.Name, food.Group, food.Unit, food.Per100, food.Allergens, food.Measures,
                food.TacoNumber, file.Version))]);
    }

    private record SeedFile(int Version, string Source, IReadOnlyList<SeedFood> Foods);

    private record SeedFood(
        string Code,
        string Name,
        FoodGroup Group,
        FoodUnit Unit,
        NutritionPer100 Per100,
        IReadOnlyList<Restriction> Allergens,
        IReadOnlyList<HouseholdMeasure> Measures,
        int TacoNumber);
}
