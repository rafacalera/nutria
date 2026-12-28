using Nutria.Application.Profiles;

namespace Nutria.Application.Foods;

public record Nutrition(int Calories, Macros Macros)
{
    public static readonly Nutrition Zero = new(0, new Macros(0, 0, 0));

    public static Nutrition Sum(IEnumerable<Nutrition> parts) => parts.Aggregate(Zero, (total, part) => new Nutrition(
        total.Calories + part.Calories,
        new Macros(
            total.Macros.ProteinG + part.Macros.ProteinG,
            total.Macros.CarbsG + part.Macros.CarbsG,
            total.Macros.FatG + part.Macros.FatG)));
}
