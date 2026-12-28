using Nutria.Adapters.Foods;
using Nutria.Application.Foods;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Foods;

public class FoodSeedTests
{
    [Fact]
    public void Retires_foods_that_left_the_seed()
    {
        var seed = new FoodSeed(2, [TestFoods.Rice with { SeedVersion = 2 }]);

        var changes = seed.GetChanges([TestFoods.Rice, TestFoods.Yogurt]);

        Assert.Equal(
            [("white-rice", false), ("plain-yogurt", true)], changes.Select(food => (food.Code, food.IsRetired)));
    }

    [Fact]
    public void Changes_nothing_when_the_version_is_already_stored()
    {
        var seed = new FoodSeed(1, [TestFoods.Rice, TestFoods.Yogurt]);

        Assert.Empty(seed.GetChanges([TestFoods.Rice]));
    }

    [Fact]
    public void The_seed_file_has_consistent_foods()
    {
        var foods = FoodSeedFile.Read().Foods;

        Assert.Distinct(foods.Select(food => food.Code));
        Assert.Distinct(foods.Select(food => food.Name));
        Assert.All(foods, food =>
        {
            Assert.NotEmpty(food.Measures);
            Assert.All(food.Measures, measure => Assert.True(measure.Amount > 0));
            Assert.InRange(food.Per100.ProteinG + food.Per100.CarbsG + food.Per100.FatG, 0, 105);
        });
    }

    [Theory]
    [InlineData(Restriction.Lactose, FoodGroup.Dairy)]
    [InlineData(Restriction.Seafood, FoodGroup.Seafood)]
    [InlineData(Restriction.Meat, FoodGroup.Meat)]
    [InlineData(Restriction.Eggs, FoodGroup.Egg)]
    public void The_seed_file_marks_every_food_of_a_restricted_group(Restriction restriction, FoodGroup group)
    {
        var foods = FoodSeedFile.Read().Foods.Where(food => food.Group == group);

        Assert.All(foods, food => Assert.Contains(restriction, food.Allergens));
    }

    [Fact]
    public void The_seed_file_leaves_enough_choice_under_every_restriction_at_once()
    {
        var foods = FoodSeedFile.Read().Foods.Where(food => food.Fits(Enum.GetValues<Restriction>())).ToList();

        Assert.All(
            new[] { FoodGroup.Grain, FoodGroup.Vegetable, FoodGroup.Fruit, FoodGroup.Legume, FoodGroup.Nut },
            group => Assert.Contains(foods, food => food.Group == group));
    }
}
