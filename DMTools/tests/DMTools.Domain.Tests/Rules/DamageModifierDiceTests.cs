using DMTools.Domain.Rules;

namespace DMTools.Domain.Tests.Rules;

public sealed class DamageModifierDiceTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(8, 2)]
    [InlineData(9, 3)]
    [InlineData(12, 3)]
    [InlineData(13, 4)]
    [InlineData(16, 4)]
    [InlineData(17, 5)]
    [InlineData(20, 5)]
    [InlineData(21, 6)]
    [InlineData(30, 6)]
    public void One_more_d6_every_four_challenge_ratings(int challengeRating, int expectedCount) =>
        Assert.Equal(new Dice(expectedCount, 6), DamageModifierDice.DefaultFor(challengeRating));

    [Fact]
    public void Dice_are_written_as_count_d_size() => Assert.Equal("2d6", new Dice(2, 6).ToString());
}
