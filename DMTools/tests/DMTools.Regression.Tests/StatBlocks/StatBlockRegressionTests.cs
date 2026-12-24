using DMTools.Core.StatBlocks;
using DMTools.Domain.Monsters;
using DMTools.TestKit;

namespace DMTools.Regression.Tests.StatBlocks;

/// <summary>The stat blocks still produce the HTML recorded from DM Tools 1.x (Approved/statblock-*.approved.html).</summary>
public class StatBlockRegressionTests(ShippedDatabaseContent database) : IClassFixture<ShippedDatabaseContent>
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
        MonsterStatBlock statBlock = database.Monsters.FindStatBlock(database.FirstMonsterNamed(monsterName))!;

        string html = StatBlockLines.Of(StatBlockRenderer.Render(statBlock));

        ApprovedFile.Verify(html, $"statblock-{monsterName.ToLowerInvariant().Replace(' ', '-')}", "html");
    }
}
