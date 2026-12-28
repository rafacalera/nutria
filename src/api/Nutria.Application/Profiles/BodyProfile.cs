namespace Nutria.Application.Profiles;

public record BodyProfile(
    Sex Sex,
    DateOnly BirthDate,
    decimal HeightCm,
    decimal WeightKg,
    Goal Goal,
    ActivityLevel Activity)
{
    public decimal Bmi => WeightKg / (HeightCm / 100m * (HeightCm / 100m));

    public int AgeOn(DateOnly date)
    {
        var age = date.Year - BirthDate.Year;

        return BirthDate.AddYears(age) > date ? age - 1 : age;
    }
}
