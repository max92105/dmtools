using DMTools.Core.Loot;
using DMTools.Domain.Loot;

namespace DMTools.Core.Tests.Loot;

public sealed class LootCatalogTests
{
    [Fact]
    public void A_table_named_like_a_DMG_table_never_takes_its_place()
    {
        var mine = new LootTable { Name = "DMG Magic Item Table A" };
        var dmg = new LootTable { Name = "DMG Magic Item Table A", Source = LootTable.DungeonMastersGuideSource };
        var catalog = new LootCatalog([], [], [mine, dmg], _ => []);

        Assert.Same(dmg, catalog.FindTableNamed("dmg magic item table a"));
    }
}
