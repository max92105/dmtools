using DMTools.Helpers;
using DMTools.TestKit;

namespace DMTools.Regression.Tests.Legacy;

[Collection(SharedLegacyDatabase.Name)]
public class StatBlockRegressionTests(LegacyDatabaseFixture database)
{
    /// <summary>A simple creature, a spellcaster, a legendary one with lair actions, a dragon, an aberration.</summary>
    [Theory]
    [InlineData("Goblin")]
    [InlineData("Mage")]
    [InlineData("Lich")]
    [InlineData("Adult Red Dragon")]
    [InlineData("Aboleth")]
    public void Stat_block_is_unchanged(string monsterName)
    {
        using var culture = CultureScope.English();

        string html = StatBlockHelper.GenerateMonsterWithId(database.MonsterId(monsterName));

        ApprovedFile.Verify(html, $"statblock-{monsterName.ToLowerInvariant().Replace(' ', '-')}", "html");
    }
}
