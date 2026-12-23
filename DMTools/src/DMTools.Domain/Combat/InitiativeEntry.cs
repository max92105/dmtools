namespace DMTools.Domain.Combat;

/// <summary>A combatant in the initiative order of the fight in progress: a monster or a player character.</summary>
public sealed class InitiativeEntry : IEntity
{
    /// <summary>The colour of the first wave of monsters, as "#RRGGBB".</summary>
    public const string DefaultWaveColor = "#E69A28";

    /// <summary>The highest level of exhaustion; the next one is death.</summary>
    public const int MaxExhaustionLevel = 6;

    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>The monster, or <see cref="Guid.Empty"/> for a player character.</summary>
    public Guid MonsterId { get; set; }

    /// <summary>The player character, or <see cref="Guid.Empty"/> for a monster.</summary>
    public Guid PlayerCharacterId { get; set; }

    /// <summary>The name shown in the order ("3 - Goblin").</summary>
    public string Name { get; set; } = "";

    public int Initiative { get; set; }

    /// <summary>Order among combatants with the same initiative (0 first).</summary>
    public int TieBreaker { get; set; }

    /// <summary>True for the combatant whose turn it is.</summary>
    public bool IsCurrentTurn { get; set; }

    public int DexterityModifier { get; set; }

    public int ArmorClass { get; set; }

    public int HitPoints { get; set; }

    public int MaxHitPoints { get; set; }

    /// <summary>The group of monsters it arrived with (1 first); 0 for a player character.</summary>
    public int Wave { get; set; }

    /// <summary>The colour that marks its wave, as "#RRGGBB".</summary>
    public string WaveColor { get; set; } = DefaultWaveColor;

    /// <summary>The monster's condition immunities, to warn before a condition is applied.</summary>
    public string ConditionImmunities { get; set; } = "";

    /// <summary>0 to <see cref="MaxExhaustionLevel"/>.</summary>
    public int ExhaustionLevel { get; set; }

    public bool IsBlinded { get; set; }

    public bool IsCharmed { get; set; }

    public bool IsDeafened { get; set; }

    public bool IsFrightened { get; set; }

    public bool IsGrappled { get; set; }

    public bool IsIncapacitated { get; set; }

    public bool IsInvisible { get; set; }

    public bool IsParalyzed { get; set; }

    public bool IsPetrified { get; set; }

    public bool IsPoisoned { get; set; }

    public bool IsProne { get; set; }

    public bool IsRestrained { get; set; }

    public bool IsStunned { get; set; }

    public bool IsUnconscious { get; set; }
}
