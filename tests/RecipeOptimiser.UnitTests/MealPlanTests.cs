using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.UnitTests;

public class MealPlanTests
{
    [Fact]
    public void Plans_cooking_the_same_dishes_are_equal()
    {
        var first = new MealPlan([new("Pizza", 2), new("Pie", 0), new("Pasta", 1)]);
        var second = new MealPlan([new("pasta", 1), new("pizza", 2)]);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.Equal(0, first.CountOf("Pie"));
    }

    [Fact]
    public void Plans_with_different_counts_are_not_equal() =>
        Assert.NotEqual(new MealPlan([new("Pizza", 2)]), new MealPlan([new("Pizza", 1)]));

    [Theory]
    [InlineData("Pie", -1)]
    [InlineData("pizza", 1)]
    public void Negative_or_repeated_counts_are_rejected(string name, int count) =>
        Assert.Throws<DomainValidationException>(() => new MealPlan([new("Pizza", 1), new(name, count)]));
}
