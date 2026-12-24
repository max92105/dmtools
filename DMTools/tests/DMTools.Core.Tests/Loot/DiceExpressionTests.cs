using DMTools.Core.Loot;
using DMTools.Core.Tests.Fakes;

namespace DMTools.Core.Tests.Loot;

public class DiceExpressionTests
{
    [Fact]
    public void A_number_is_rolled_as_it_is() => Assert.Equal(3, DiceExpression.Roll("3", new ScriptedDice()));

    [Fact]
    public void Dice_add_their_bonus() => Assert.Equal(10, DiceExpression.Roll("2d6+1", new ScriptedDice(4, 5)));

    [Theory]
    [InlineData("4d6*100")]
    [InlineData("4d6 x 100")]
    [InlineData("4d6 × 100")]
    public void A_multiplier_multiplies_the_dice(string expression) => Assert.Equal(1000, DiceExpression.Roll(expression, new ScriptedDice(1, 2, 3, 4)));

    [Fact]
    public void One_die_needs_no_count() => Assert.Equal(17, DiceExpression.Roll("d20", new ScriptedDice(17)));

    [Theory]
    [InlineData("")]
    [InlineData("a few")]
    public void Text_that_is_not_a_quantity_counts_as_one(string expression) => Assert.Equal(1, DiceExpression.Roll(expression, new ScriptedDice()));

    [Fact]
    public void A_quantity_is_never_negative() => Assert.Equal(0, DiceExpression.Roll("1d4-5", new ScriptedDice(2)));

    [Theory]
    [InlineData("2", true)]
    [InlineData("1d4", true)]
    [InlineData("3d6*10", true)]
    [InlineData("", false)]
    [InlineData("two", false)]
    public void A_quantity_is_valid_when_it_is_a_number_or_dice(string expression, bool expected) => Assert.Equal(expected, DiceExpression.IsValid(expression));
}
