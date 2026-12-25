using DMTools.Domain.Monsters;

namespace DMTools.TestKit.Monsters;

/// <summary>
/// A stat block with every kind of part, and fixed ids: its monster archive is the reference of the archive format
/// (DM Tools 1.x's), approved in the regression tests and checked once with DM Tools 1.x's own import (phase 7).
/// </summary>
public static class ReferenceStatBlock
{
    public const string Name = "Reference Dragon";

    public static readonly Guid MonsterId = Id(1);

    public static MonsterStatBlock Create()
    {
        Guid monster = MonsterId;
        return new MonsterStatBlock(Monster())
        {
            AbilityScores = [.. Abilities.All.Select((ability, index) => new AbilityScore
            {
                Id = Id(100 + index), MonsterId = monster, AbilityId = ability.Id, Score = 9 + (index * 3), SavingThrowBonus = index % 2 == 0 ? index + 2 : 0,
            })],
            Skills =
            [
                new MonsterSkill { Id = Id(200), MonsterId = monster, SkillId = Skills.Perception.Id, Bonus = 12 },
                new MonsterSkill { Id = Id(201), MonsterId = monster, SkillId = Skills.SleightOfHand.Id, Bonus = 5 },
                new MonsterSkill { Id = Id(202), MonsterId = monster, SkillId = Skills.Stealth.Id, Bonus = 6 },
            ],
            Traits =
            [
                new MonsterTrait { Id = Id(300), MonsterId = monster, Name = "Legendary Resistance (3/Day)", Description = "If the dragon fails a saving throw, it can choose to succeed instead.", SortOrder = 0 },
                new MonsterTrait { Id = Id(301), MonsterId = monster, Name = "Amphibious", Description = "The dragon can breathe air and water.", AttackBonus = 0, SortOrder = 1 },
            ],
            Actions = Actions(monster),
            Speeds =
            [
                new MonsterSpeed { Id = Id(500), MonsterId = monster, SpeedType = SpeedTypes.Walk, Value = 40, SortOrder = 0 },
                new MonsterSpeed { Id = Id(501), MonsterId = monster, SpeedType = SpeedTypes.Fly, Value = 80, SortOrder = 1 },
            ],
            Senses =
            [
                new MonsterSense { Id = Id(600), MonsterId = monster, SenseType = SenseTypes.Blindsight, Value = 30, SortOrder = 0 },
                new MonsterSense { Id = Id(601), MonsterId = monster, SenseType = SenseTypes.Darkvision, Value = 120, SortOrder = 1 },
            ],
            DamageModifiers =
            [
                new DamageModifier { Id = Id(700), MonsterId = monster, DamageType = "Fire", ModifierType = DamageModifierTypes.Immunity, SortOrder = 0 },
                new DamageModifier { Id = Id(701), MonsterId = monster, DamageType = "Cold", ModifierType = DamageModifierTypes.Resistance, DiceCount = 2, DiceSize = 6, SortOrder = 1 },
            ],
            ArmorClasses =
            [
                new ArmorClassEntry { Id = Id(800), MonsterId = monster, Label = "natural armor", Value = 18, SortOrder = 0 },
                new ArmorClassEntry { Id = Id(801), MonsterId = monster, Label = "with mage armor", Value = 20, SortOrder = 1 },
            ],
        };
    }

    private static Monster Monster() => new()
    {
        Id = MonsterId,
        Name = Name,
        Size = "Large",
        Type = "Dragon",
        Subtype = "chromatic",
        Alignment = "Chaotic Evil",
        ArmorClass = 18,
        HitPoints = 178,
        HitDice = "17d12 + 68",
        ChallengeRating = 10,
        ProficiencyBonus = 4,
        LegendaryActionCount = 3,
        LairActionsIntro = "On initiative count 20, the dragon takes a lair action.",
        RegionalEffects = "The land within 6 miles of the lair is scorched.",
        Languages = "Common, Draconic",
        ConditionImmunities = "frightened",
        Source = "Homebrew",
        Speed = "40 ft., fly 80 ft.",
        Senses = "blindsight 30 ft., darkvision 120 ft.",
        DamageVulnerabilities = "",
        DamageResistances = "cold",
        DamageImmunities = "fire",
    };

    private static List<MonsterAction> Actions(Guid monster) =>
    [
        new MonsterAction { Id = Id(400), MonsterId = monster, Name = "Multiattack", Description = "The dragon makes three attacks.", SortOrder = 0 },
        new MonsterAction
        {
            Id = Id(401), MonsterId = monster, Name = "Bite", Range = "Melee (10 ft.)", AttackAbility = "STR", AttackBonus = 10,
            DamageDice = "2d10", DamageBonus = 6, DamageType = "piercing", SortOrder = 1,
        },
        new MonsterAction
        {
            Id = Id(402), MonsterId = monster, Name = "Claw", Range = "Melee (5 ft.)", AttackAbility = "STR", OverrideAttackBonus = true, AttackBonus = 11,
            DamageDice = "2d6", DamageBonus = 6, DamageType = "slashing", SortOrder = 2,
        },
        new MonsterAction { Id = Id(403), MonsterId = monster, Name = "Tail Swipe", Description = "The dragon makes a tail attack.", IsLegendary = true, SortOrder = 3 },
        new MonsterAction { Id = Id(404), MonsterId = monster, Name = "Magma Eruption", Description = "Magma erupts from a point on the ground.", IsLair = true, SortOrder = 4 },
        new MonsterAction { Id = Id(405), MonsterId = monster, Name = "Wing Flap", Description = "The dragon beats its wings.", IsBonus = true, SortOrder = 5 },
        new MonsterAction { Id = Id(406), MonsterId = monster, Name = "Tail Parry", Description = "The dragon adds 3 to its AC.", IsReaction = true, SortOrder = 6 },
    ];

    private static Guid Id(int number) => new($"00000000-0000-0000-0000-{number:D12}");
}
