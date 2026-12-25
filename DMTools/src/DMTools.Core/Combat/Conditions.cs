using DMTools.Domain.Combat;

namespace DMTools.Core.Combat;

/// <summary>The 14 conditions of the rules, each a flag of a combatant, and the immunities of a monster.</summary>
public static class Conditions
{
    /// <summary>The conditions, in the rules' order, with their flag.</summary>
    public static IReadOnlyList<Condition> All { get; } =
    [
        new("Blinded", entry => entry.IsBlinded, (entry, value) => entry.IsBlinded = value),
        new("Charmed", entry => entry.IsCharmed, (entry, value) => entry.IsCharmed = value),
        new("Deafened", entry => entry.IsDeafened, (entry, value) => entry.IsDeafened = value),
        new("Frightened", entry => entry.IsFrightened, (entry, value) => entry.IsFrightened = value),
        new("Grappled", entry => entry.IsGrappled, (entry, value) => entry.IsGrappled = value),
        new("Incapacitated", entry => entry.IsIncapacitated, (entry, value) => entry.IsIncapacitated = value),
        new("Invisible", entry => entry.IsInvisible, (entry, value) => entry.IsInvisible = value),
        new("Paralyzed", entry => entry.IsParalyzed, (entry, value) => entry.IsParalyzed = value),
        new("Petrified", entry => entry.IsPetrified, (entry, value) => entry.IsPetrified = value),
        new("Poisoned", entry => entry.IsPoisoned, (entry, value) => entry.IsPoisoned = value),
        new("Prone", entry => entry.IsProne, (entry, value) => entry.IsProne = value),
        new("Restrained", entry => entry.IsRestrained, (entry, value) => entry.IsRestrained = value),
        new("Stunned", entry => entry.IsStunned, (entry, value) => entry.IsStunned = value),
        new("Unconscious", entry => entry.IsUnconscious, (entry, value) => entry.IsUnconscious = value),
    ];

    /// <summary>The conditions the combatant has, in the rules' order.</summary>
    public static IReadOnlyList<string> Of(InitiativeEntry entry) => [.. All.Where(condition => condition.IsOn(entry)).Select(condition => condition.Name)];

    /// <summary>Whether the monster's condition immunities ("poisoned, frightened") name the condition, as 1.x reads them.</summary>
    public static bool IsImmune(InitiativeEntry entry, string condition)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return (entry.ConditionImmunities ?? "").Split(',').Any(part => part.Trim().Contains(condition, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The condition named, or null.</summary>
    public static Condition? Named(string name) => All.FirstOrDefault(condition => condition.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}

/// <summary>A condition and the flag that holds it on a combatant.</summary>
public sealed class Condition(string name, Func<InitiativeEntry, bool> isOn, Action<InitiativeEntry, bool> set)
{
    public string Name { get; } = name;

    public bool IsOn(InitiativeEntry entry) => isOn(entry);

    public void Set(InitiativeEntry entry, bool value) => set(entry, value);
}
