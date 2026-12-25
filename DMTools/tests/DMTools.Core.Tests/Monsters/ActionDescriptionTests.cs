using DMTools.Core.Monsters;

namespace DMTools.Core.Tests.Monsters;

public sealed class ActionDescriptionTests
{
    [Theory]
    [InlineData("Goblin", "The Goblin makes two attacks.")]
    [InlineData("The Tarrasque", "The Tarrasque makes two attacks.")]
    [InlineData("", "The creature makes two attacks.")]
    public void Multiattack_names_the_monster_once(string monster, string expected) =>
        Assert.Equal(expected, ActionDescription.Generate(Facts("Multiattack", monster: monster)));

    [Fact]
    public void A_melee_attack_gives_its_reach_bonus_and_average_damage() =>
        Assert.Equal(
            "Melee Weapon Attack: +4 to hit, reach 5 ft., one target. Hit: 5 (1d6 + 2) slashing damage.",
            ActionDescription.Generate(Facts("Scimitar", "Melee (5 ft.)", "Slashing", "1d6", 2, 4)));

    [Fact]
    public void A_ranged_attack_gives_its_range() =>
        Assert.Equal(
            "Ranged Weapon Attack: +4 to hit, range 80/320 ft., one target. Hit: 5 (1d6 + 2) piercing damage.",
            ActionDescription.Generate(Facts("Shortbow", "Ranged (80/320 ft.)", "piercing", "1d6", 2, 4)));

    [Fact]
    public void A_melee_or_ranged_attack_gives_both() =>
        Assert.Equal(
            "Melee or Ranged Weapon Attack: +5 to hit, reach 5 ft. or range 20/60 ft., one target. Hit: 4 (1d6 + 1) piercing damage.",
            ActionDescription.Generate(Facts("Spear", "Melee or Ranged (5 ft. or 20/60 ft.)", "piercing", "1d6", 1, 5)));

    [Fact]
    public void An_attack_without_parentheses_reaches_5_feet_and_without_dice_does_1d6() =>
        Assert.Equal(
            "Melee Weapon Attack: +2 to hit, reach 5 ft., one target. Hit: 2 (1d6 - 1) bludgeoning damage.",
            ActionDescription.Generate(Facts("Club", "Melee", "bludgeoning", "", -1, 2)));

    [Fact]
    public void A_poison_breath_is_a_constitution_save_and_others_dexterity()
    {
        Assert.Equal(
            "The Dragon exhales in a 30-foot cone. Each creature in that area must make a DC 15 Constitution saving throw, "
                + "taking 42 (12d6) poison damage on a failed save, or half as much damage on a successful one.",
            ActionDescription.Generate(Facts("Poison Breath", "", "poison", "12d6", 0, 7, "The Dragon")));
        Assert.Contains("DC 15 Dexterity", ActionDescription.Generate(Facts("Fire Breath", "", "fire", "12d6", 0, 7)), StringComparison.Ordinal);
    }

    [Fact]
    public void Frightful_presence_is_a_wisdom_save_against_8_plus_the_bonus()
    {
        string text = ActionDescription.Generate(Facts("Frightful Presence", attackBonus: 11, monster: "Ancient Red Dragon"));

        Assert.StartsWith("Each creature of Ancient Red Dragon's choice that is within 120 feet of Ancient Red Dragon", text, StringComparison.Ordinal);
        Assert.Contains("DC 19 Wisdom saving throw", text, StringComparison.Ordinal);
        Assert.EndsWith("immune to Ancient Red Dragon's Frightful Presence for the next 24 hours.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Dice_too_large_to_work_out_give_the_bonus_as_the_average() =>
        Assert.Equal(
            "Melee Weapon Attack: +2 to hit, reach 5 ft., one target. Hit: 3 (99999999999d6 + 3) bludgeoning damage.",
            ActionDescription.Generate(Facts("Club", "Melee", "bludgeoning", "99999999999d6", 3, 2)));

    [Fact]
    public void Anything_else_is_a_placeholder() =>
        Assert.Equal("[Description]", ActionDescription.Generate(Facts("Teleport")));

    private static ActionFacts Facts(
        string name, string range = "", string damageType = "", string dice = "", int damageBonus = 0, int attackBonus = 0, string monster = "Goblin") =>
        new(name, range, damageType, dice, damageBonus, attackBonus, monster);
}
