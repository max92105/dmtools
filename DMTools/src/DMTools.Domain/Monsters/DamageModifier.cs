namespace DMTools.Domain.Monsters;

/// <summary>
/// A damage vulnerability, resistance or immunity of a monster. Vulnerabilities and resistances carry a homebrew dice
/// pool ("Fire (2d6)"); immunities have none.
/// </summary>
public sealed class DamageModifier : IMonsterPart, IOrdered
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MonsterId { get; set; }

    /// <summary>One of <see cref="DamageTypes.All"/>, or a custom damage type.</summary>
    public string DamageType { get; set; } = "";

    /// <summary>One of <see cref="DamageModifierTypes"/>.</summary>
    public string ModifierType { get; set; } = "";

    public int DiceCount { get; set; }

    /// <summary>Faces of the dice (6 for d6).</summary>
    public int DiceSize { get; set; }

    /// <summary>Position in the stat block (0 first).</summary>
    public int SortOrder { get; set; }
}
