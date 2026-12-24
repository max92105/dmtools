using DMTools.Domain.Monsters.Text;
using DMTools.Domain.Rules;

namespace DMTools.Domain.Monsters;

/// <summary>
/// Statistics of a monster made before they were structured (DM Tools 1.0, or a monster archive of that time): its
/// armor class entry, speeds, senses and damage modifiers, read from its old text fields.
/// </summary>
public static class OldMonsterStatistics
{
    /// <summary>The stat block with each kind of statistic it lacks read from the monster's text; a kind it has is kept.</summary>
    public static MonsterStatBlock Complete(MonsterStatBlock statBlock)
    {
        Monster monster = statBlock.Monster;
        return statBlock with
        {
            ArmorClasses = statBlock.ArmorClasses.Count > 0 || monster.ArmorClass <= 0
                ? statBlock.ArmorClasses
                : [new ArmorClassEntry { MonsterId = monster.Id, Value = monster.ArmorClass }],
            Speeds = statBlock.Speeds.Count > 0 ? statBlock.Speeds : SpeedText.Parse(monster.Id, monster.Speed),
            Senses = statBlock.Senses.Count > 0 ? statBlock.Senses : SenseText.Parse(monster.Id, monster.Senses),
            DamageModifiers = statBlock.DamageModifiers.Count > 0 ? statBlock.DamageModifiers : DamageModifiersOf(monster),
        };
    }

    private static List<DamageModifier> DamageModifiersOf(Monster monster)
    {
        Dice dice = DamageModifierDice.DefaultFor(monster.ChallengeRating);
        Dice noDice = new(0, 0);
        return
        [
            .. DamageTypeText.Parse(monster.DamageVulnerabilities).Select(type => Modifier(monster, type, DamageModifierTypes.Vulnerability, dice)),
            .. DamageTypeText.Parse(monster.DamageResistances).Select(type => Modifier(monster, type, DamageModifierTypes.Resistance, dice)),
            .. DamageTypeText.Parse(monster.DamageImmunities).Select(type => Modifier(monster, type, DamageModifierTypes.Immunity, noDice)),
        ];
    }

    private static DamageModifier Modifier(Monster monster, string damageType, string modifierType, Dice dice) =>
        new()
        {
            MonsterId = monster.Id,
            DamageType = damageType,
            ModifierType = modifierType,
            DiceCount = dice.Count,
            DiceSize = dice.Size,
        };
}
