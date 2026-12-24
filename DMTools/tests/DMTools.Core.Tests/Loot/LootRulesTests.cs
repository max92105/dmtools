using DMTools.Core.Loot;
using DMTools.Core.Tests.Fakes;

namespace DMTools.Core.Tests.Loot;

public class LootRulesTests
{
    [Fact]
    public void A_weighted_pick_follows_the_weights()
    {
        (string Name, int Weight)[] items = [("a", 1), ("never", 0), ("c", 3)];

        Assert.Equal("a", RandomPicks.PickWeighted(items, item => item.Weight, new ScriptedDice().ThenIndexes(0)).Name);
        Assert.Equal("c", RandomPicks.PickWeighted(items, item => item.Weight, new ScriptedDice().ThenIndexes(1)).Name);
    }

    [Fact]
    public void Nothing_is_picked_when_no_element_has_a_weight()
        => Assert.Null(RandomPicks.PickWeighted(["x"], _ => 0, new ScriptedDice()));

    [Fact]
    public void Distinct_picks_take_the_lowest_sort_keys()
        => Assert.Equal(["c", "a"], RandomPicks.PickDistinct(["a", "b", "c"], 2, new ScriptedDice().ThenSortKeys(5, 9, 1)));

    [Theory]
    [InlineData("150 gp", "150", "gp")]
    [InlineData("3d6*10 SP", "3d6*10", "sp")]
    public void A_coin_line_gives_its_dice_and_denomination(string name, string dice, string coin)
    {
        Assert.True(Coins.TryParseEntry(name, out string foundDice, out string foundCoin));
        Assert.Equal((dice, coin), (foundDice, foundCoin));
    }

    [Fact]
    public void Coins_are_worth_their_value_in_gold()
    {
        Assert.Equal(0.01m, Coins.ValueInGold("cp"));
        Assert.Equal(10m, Coins.ValueInGold("PP"));
        Assert.Equal("electrum pieces", Coins.NameOf("ep"));
    }

    [Theory]
    [InlineData("Spell Scroll (3rd Level)", 3)]
    [InlineData("spell scroll (cantrip)", 0)]
    [InlineData("Spell Scroll (1st-level)", 1)]
    public void A_spell_scroll_line_gives_its_level(string name, int level) => Assert.Equal(level, SpellScrolls.LevelOf(name));

    [Fact]
    public void Other_lines_are_not_spell_scrolls() => Assert.Null(SpellScrolls.LevelOf("Potion of Healing"));

    [Fact]
    public void A_spell_scroll_is_named_by_its_level() => Assert.Equal("Spell Scroll (2nd Level)", SpellScrolls.NameOf(2));
}
