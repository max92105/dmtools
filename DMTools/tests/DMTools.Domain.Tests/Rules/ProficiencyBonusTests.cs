using DMTools.Domain.Rules;

namespace DMTools.Domain.Tests.Rules;

public sealed class ProficiencyBonusTests
{
    public static TheoryData<decimal, int> MonsterManualTable => new()
    {
        { 0m, 2 }, { 0.125m, 2 }, { 0.25m, 2 }, { 0.5m, 2 }, { 1m, 2 }, { 4m, 2 },
        { 5m, 3 }, { 8m, 3 }, { 9m, 4 }, { 12m, 4 }, { 13m, 5 }, { 16m, 5 }, { 17m, 6 }, { 20m, 6 },
        { 21m, 7 }, { 24m, 7 }, { 25m, 8 }, { 28m, 8 }, { 29m, 9 }, { 30m, 9 },
    };

    [Theory]
    [MemberData(nameof(MonsterManualTable))]
    public void Monster_bonus_follows_the_Monster_Manual_table(decimal challengeRating, int expected) =>
        Assert.Equal(expected, ProficiencyBonus.ForChallengeRating(challengeRating));

    [Theory]
    [InlineData(1, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    [InlineData(9, 4)]
    [InlineData(13, 5)]
    [InlineData(17, 6)]
    [InlineData(20, 6)]
    public void Character_bonus_grows_every_four_levels(int level, int expected) =>
        Assert.Equal(expected, ProficiencyBonus.ForLevel(level));

    [Fact]
    public void A_level_below_1_counts_as_level_1() => Assert.Equal(2, ProficiencyBonus.ForLevel(0));
}
