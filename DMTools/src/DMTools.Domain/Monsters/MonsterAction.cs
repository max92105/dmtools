namespace DMTools.Domain.Monsters;

/// <summary>An action, bonus action, reaction, legendary action or lair action of a monster.</summary>
public sealed class MonsterAction : IMonsterPart, IOrdered
{
    private const string MultiattackName = "Multiattack";

    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MonsterId { get; set; }

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    public bool IsBonus { get; set; }

    public bool IsReaction { get; set; }

    public bool IsLegendary { get; set; }

    public bool IsLair { get; set; }

    /// <summary>"Melee (5 ft.)", "Ranged (80/320 ft.)"... Empty for an action that is not an attack.</summary>
    public string Range { get; set; } = "";

    /// <summary>The ability the attack uses ("STR", "DEX"...), to work out <see cref="AttackBonus"/>.</summary>
    public string AttackAbility { get; set; } = "";

    public int AttackBonus { get; set; }

    /// <summary>True when <see cref="AttackBonus"/> was typed in instead of worked out from the ability.</summary>
    public bool OverrideAttackBonus { get; set; }

    /// <summary>e.g. "2d6".</summary>
    public string DamageDice { get; set; } = "";

    public int DamageBonus { get; set; }

    public string DamageType { get; set; } = "";

    /// <summary>Position among the monster's actions (0 first).</summary>
    public int SortOrder { get; set; }

    /// <summary>True for the Multiattack action, which the stat block always shows first.</summary>
    public bool IsMultiattack() => Name.TrimStart().StartsWith(MultiattackName, StringComparison.OrdinalIgnoreCase);
}
