using DMTools.Core.Monsters;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Tests.Monsters;

public sealed class PartLibraryTests
{
    private static readonly AbilityChoice Strength4 = new("STR", 4);

    [Theory]
    [InlineData("The goblin hides. Goblins hide.", "The kobold hides. Goblins hide.")]
    [InlineData("GOBLIN, Goblin's turn", "kobold, kobold's turn")]
    public void The_monster_name_is_replaced_as_a_whole_word_whatever_its_case(string text, string expected) =>
        Assert.Equal(expected, PartLibrary.ReplaceMonsterName(text, "Goblin", "kobold"));

    [Fact]
    public void A_name_ending_in_punctuation_is_replaced_and_a_dollar_in_the_new_name_is_written_as_it_is() =>
        Assert.Equal(
            "The Rat $1 bites. Giant Rat (Diseased)s",
            PartLibrary.ReplaceMonsterName("The Giant Rat (Diseased) bites. Giant Rat (Diseased)s", "Giant Rat (Diseased)", "Rat $1"));

    [Fact]
    public void Without_a_name_on_either_side_the_text_is_kept() =>
        Assert.Equal("The goblin hides.", PartLibrary.ReplaceMonsterName("The goblin hides.", "", "Kobold"));

    [Fact]
    public void Recalculating_rewrites_every_dc_and_attack_bonus() =>
        Assert.Equal(
            "Melee Weapon Attack: +7 to hit. DC 15 Strength saving throw, or DC 15 again.",
            PartLibrary.Recalculate("Melee Weapon Attack: +4 to hit. DC 12 Strength saving throw, or dc 13 again.", 15, 7));

    [Fact]
    public void An_action_applied_with_an_ability_uses_it_and_its_numbers()
    {
        var bite = new MonsterAction
        {
            Name = "Wolf Bite",
            Description = "Melee Weapon Attack: +4 to hit. The wolf bites: DC 11 Strength saving throw.",
            AttackAbility = "DEX",
            OverrideAttackBonus = true,
            AttackBonus = 9,
            Range = "Melee (5 ft.)",
            DamageDice = "2d4",
            DamageBonus = 2,
            DamageType = "piercing",
        };

        MonsterAction applied = PartLibrary.ApplyAction(new LibraryEntry<MonsterAction>("Wolf", bite), "Bear", Strength4, 3);

        Assert.Equal("Bear Bite", applied.Name);
        Assert.Equal("Melee Weapon Attack: +7 to hit. The Bear bites: DC 15 Strength saving throw.", applied.Description);
        Assert.Equal(("STR", false, 7), (applied.AttackAbility, applied.OverrideAttackBonus, applied.AttackBonus));
        Assert.Equal(("Melee (5 ft.)", "2d4", 2, "piercing"), (applied.Range, applied.DamageDice, applied.DamageBonus, applied.DamageType));
        Assert.NotEqual(bite.Id, applied.Id);
    }

    [Fact]
    public void An_action_applied_without_an_ability_keeps_its_numbers()
    {
        var bite = new MonsterAction { Name = "Bite", Description = "+4 to hit", AttackAbility = "DEX", OverrideAttackBonus = true, AttackBonus = 9 };

        MonsterAction applied = PartLibrary.ApplyAction(new LibraryEntry<MonsterAction>("Wolf", bite), "Bear", null, 3);

        Assert.Equal(("+4 to hit", "DEX", true, 9), (applied.Description, applied.AttackAbility, applied.OverrideAttackBonus, applied.AttackBonus));
    }

    [Fact]
    public void A_trait_keeps_its_name_and_gets_an_attack_bonus_only_when_it_attacks()
    {
        var keen = new MonsterTrait { Name = "Wolf Senses", Description = "The wolf smells. DC 10." };
        var spit = new MonsterTrait { Name = "Spit", Description = "+3 to hit, the wolf spits." };

        MonsterTrait keenApplied = PartLibrary.ApplyTrait(new LibraryEntry<MonsterTrait>("Wolf", keen), "Bear", Strength4, 2);
        MonsterTrait spitApplied = PartLibrary.ApplyTrait(new LibraryEntry<MonsterTrait>("Wolf", spit), "Bear", Strength4, 2);

        Assert.Equal(("Wolf Senses", "The Bear smells. DC 14.", 0), (keenApplied.Name, keenApplied.Description, keenApplied.AttackBonus));
        Assert.Equal(("+6 to hit, the Bear spits.", 6), (spitApplied.Description, spitApplied.AttackBonus));
    }

    [Fact]
    public void A_trait_applied_without_an_ability_keeps_its_attack_bonus()
    {
        var spit = new MonsterTrait { Name = "Spit", Description = "+3 to hit.", AttackBonus = 3 };

        Assert.Equal(3, PartLibrary.ApplyTrait(new LibraryEntry<MonsterTrait>("Wolf", spit), "Bear", null, 2).AttackBonus);
    }
}
