using DMTools.Domain.Monsters;

namespace DMTools.Presentation.Tests.Monsters.Editor;

/// <summary>Stat blocks for the editor's tests.</summary>
internal static class Goblins
{
    /// <summary>A small but complete goblin: every kind of part once.</summary>
    public static MonsterStatBlock Goblin()
    {
        var monster = new Monster
        {
            Name = "Goblin",
            Size = "Small",
            Type = "Humanoid",
            Subtype = "Goblinoid",
            Alignment = "Neutral Evil",
            HitPoints = 7,
            HitDice = "2d6",
            ChallengeRating = 0.25m,
            Languages = "Common, Goblin",
            Source = "MM",
        };
        Guid id = monster.Id;
        return new MonsterStatBlock(monster)
        {
            AbilityScores = [.. Abilities.All.Select(ability => new AbilityScore { MonsterId = id, AbilityId = ability.Id, Score = ability == Abilities.Dexterity ? 14 : 10 })],
            Skills = [new MonsterSkill { MonsterId = id, SkillId = Skills.Stealth.Id, Bonus = 6 }],
            ArmorClasses = [new ArmorClassEntry { MonsterId = id, Label = "leather armor, shield", Value = 15 }],
            Speeds = [new MonsterSpeed { MonsterId = id, SpeedType = SpeedTypes.Walk, Value = 30 }],
            Senses = [new MonsterSense { MonsterId = id, SenseType = SenseTypes.Darkvision, Value = 60 }],
            Traits = [new MonsterTrait { MonsterId = id, Name = "Nimble Escape", Description = "The goblin can take the Disengage or Hide action as a bonus action." }],
            Actions = [new MonsterAction { MonsterId = id, Name = "Scimitar", AttackAbility = "DEX", Range = "Melee (5 ft.)", DamageDice = "1d6", DamageBonus = 2, DamageType = "Slashing" }],
        };
    }
}
