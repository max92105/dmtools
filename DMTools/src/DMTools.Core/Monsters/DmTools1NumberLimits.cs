using DMTools.Domain.Characters;
using DMTools.Domain.Combat;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Monsters;

/// <summary>
/// The numbers of a stat block or a player character that DM Tools 1.x keeps in 16 bits (up to 32,767): its archives
/// write them that way, and the WPF app, which shares the database until it is replaced, cannot read a larger one.
/// </summary>
public static class DmTools1NumberLimits
{
    /// <summary>What does not fit, in plain words ("Goblin: hit points (40000)"); empty when everything fits.</summary>
    public static IReadOnlyList<string> Problems(MonsterStatBlock statBlock)
    {
        ArgumentNullException.ThrowIfNull(statBlock);
        return ProblemsOf(statBlock.Monster.Name, Numbers(statBlock));
    }

    /// <exception cref="ArgumentException">A number does not fit.</exception>
    public static void EnsureFits(MonsterStatBlock statBlock) => ThrowIfAny(Problems(statBlock), nameof(statBlock));

    /// <exception cref="ArgumentException">A number does not fit.</exception>
    public static void EnsureFits(PlayerCharacter character)
    {
        ArgumentNullException.ThrowIfNull(character);
        ThrowIfAny(ProblemsOf(character.Name, Numbers(character)), nameof(character));
    }

    /// <exception cref="ArgumentException">A number of a combatant does not fit.</exception>
    public static void EnsureFits(IEnumerable<InitiativeEntry> fight)
    {
        ArgumentNullException.ThrowIfNull(fight);
        ThrowIfAny([.. fight.SelectMany(entry => ProblemsOf(entry.Name, Numbers(entry)))], nameof(fight));
    }

    private static List<string> ProblemsOf(string name, IEnumerable<(string What, int Value)> numbers) =>
        [.. numbers.Where(number => number.Value is < short.MinValue or > short.MaxValue).Select(number => $"{name}: {number.What} ({number.Value})")];

    private static void ThrowIfAny(IReadOnlyList<string> problems, string parameterName)
    {
        if (problems.Count > 0)
        {
            throw new ArgumentException("These numbers are too large (the most is 32,767): " + string.Join("; ", problems), parameterName);
        }
    }

    // The numbers 1.x keeps in 16 bits in a fight (its initiative, tie breaker, wave and exhaustion are 32 bits).
    private static IEnumerable<(string What, int Value)> Numbers(InitiativeEntry entry) =>
    [
        ("hit points", entry.HitPoints), ("max hit points", entry.MaxHitPoints), ("armor class", entry.ArmorClass),
        ("dexterity modifier", entry.DexterityModifier),
    ];

    private static IEnumerable<(string What, int Value)> Numbers(PlayerCharacter character) =>
    [
        ("level", character.Level), ("armor class", character.ArmorClass), ("initiative bonus", character.InitiativeBonus),
        ("max HP", character.MaxHp), ("passive perception", character.PassivePerception),
    ];

    private static IEnumerable<(string What, int Value)> Numbers(MonsterStatBlock statBlock)
    {
        Monster monster = statBlock.Monster;
        yield return ("armor class", monster.ArmorClass);
        yield return ("hit points", monster.HitPoints);
        yield return ("proficiency bonus", monster.ProficiencyBonus);
        yield return ("legendary actions", monster.LegendaryActionCount);

        foreach (AbilityScore score in statBlock.AbilityScores)
        {
            yield return ("ability score", score.Score);
            yield return ("saving throw", score.SavingThrowBonus);
        }

        foreach (MonsterSkill skill in statBlock.Skills)
        {
            yield return ("skill bonus", skill.Bonus);
        }

        foreach (MonsterTrait trait in statBlock.Traits)
        {
            yield return (trait.Name + " attack bonus", trait.AttackBonus);
        }

        foreach (MonsterAction action in statBlock.Actions)
        {
            yield return (action.Name + " attack bonus", action.AttackBonus);
            yield return (action.Name + " damage bonus", action.DamageBonus);
        }

        foreach (ArmorClassEntry armorClass in statBlock.ArmorClasses)
        {
            yield return ("armor class", armorClass.Value);
        }

        foreach (MonsterSpeed speed in statBlock.Speeds)
        {
            yield return (speed.SpeedType + " speed", speed.Value);
        }

        foreach (MonsterSense sense in statBlock.Senses)
        {
            yield return (sense.SenseType, sense.Value);
        }

        foreach (DamageModifier modifier in statBlock.DamageModifiers)
        {
            yield return (modifier.DamageType + " dice", modifier.DiceCount);
            yield return (modifier.DamageType + " dice size", modifier.DiceSize);
        }
    }
}
