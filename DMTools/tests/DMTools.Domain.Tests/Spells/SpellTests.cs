using DMTools.Domain.Spells;

namespace DMTools.Domain.Tests.Spells;

public sealed class SpellTests
{
    [Fact]
    public void A_cantrip_is_named_by_its_school() =>
        Assert.Equal("Evocation cantrip", new Spell { School = "Evocation" }.LevelAndSchoolText());

    [Fact]
    public void A_levelled_ritual_says_so() =>
        Assert.Equal("1st-level divination (ritual)", new Spell { Level = 1, School = "Divination", Ritual = true }.LevelAndSchoolText());

    [Theory]
    [InlineData(0, "Cantrip")]
    [InlineData(3, "3rd level")]
    public void Level_text_names_cantrips_and_levels(int level, string expected) => Assert.Equal(expected, Spell.LevelText(level));
}
