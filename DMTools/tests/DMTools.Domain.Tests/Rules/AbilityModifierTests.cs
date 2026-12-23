using DMTools.Domain.Rules;

namespace DMTools.Domain.Tests.Rules;

public sealed class AbilityModifierTests
{
    [Theory]
    [InlineData(1, -5)]
    [InlineData(8, -1)]
    [InlineData(9, -1)]
    [InlineData(10, 0)]
    [InlineData(11, 0)]
    [InlineData(12, 1)]
    [InlineData(19, 4)]
    [InlineData(30, 10)]
    public void Modifier_is_half_the_difference_from_10_rounded_down(int score, int expected) =>
        Assert.Equal(expected, AbilityModifier.For(score));
}
