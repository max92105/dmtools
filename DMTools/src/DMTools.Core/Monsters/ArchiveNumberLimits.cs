using System.Globalization;
using DMTools.Domain;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Monsters;

/// <summary>
/// The numbers of a stat block, which monster archives write in 16 bits (<see cref="WholeNumbers"/>, up to 32,767) as DM
/// Tools 1.x reads them: a monster with a larger one could not be given to a friend.
/// </summary>
public static class ArchiveNumberLimits
{
    /// <summary>What does not fit, in plain words ("Goblin: hit points (40000)"); empty when everything fits.</summary>
    public static IReadOnlyList<string> Problems(MonsterStatBlock statBlock)
    {
        ArgumentNullException.ThrowIfNull(statBlock);
        return ProblemsOf(statBlock.Monster.Name, Numbers(statBlock));
    }

    /// <exception cref="ArgumentException">A number does not fit.</exception>
    public static void EnsureFits(MonsterStatBlock statBlock) => ThrowIfAny(Problems(statBlock), nameof(statBlock));

    /// <summary>"These numbers do not fit (from -32,768 to 32,767): Goblin: hit points (40000)".</summary>
    public static string Describe(IEnumerable<string> problems) =>
        string.Create(CultureInfo.InvariantCulture, $"These numbers do not fit (from {WholeNumbers.Min:N0} to {WholeNumbers.Max:N0}): ") + string.Join("; ", problems);

    private static List<string> ProblemsOf(string name, IEnumerable<(string What, int Value)> numbers) =>
        [.. numbers.Where(number => number.Value is < WholeNumbers.Min or > WholeNumbers.Max).Select(number => $"{name}: {number.What} ({number.Value})")];

    private static void ThrowIfAny(IReadOnlyList<string> problems, string parameterName)
    {
        if (problems.Count > 0)
        {
            throw new ArgumentException(Describe(problems), parameterName);
        }
    }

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
