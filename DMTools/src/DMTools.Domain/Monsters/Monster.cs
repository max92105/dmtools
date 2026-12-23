namespace DMTools.Domain.Monsters;

/// <summary>
/// A monster: the top of its stat block. Its ability scores, skills, traits, actions, speeds, senses, damage modifiers
/// and armor classes are kept as separate parts (<see cref="MonsterStatBlock"/> brings them together).
/// </summary>
public sealed class Monster : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    /// <summary>Tiny, Small, Medium, Large, Huge or Gargantuan (free text).</summary>
    public string Size { get; set; } = "";

    /// <summary>Aberration, Beast...: one of the editable monster types.</summary>
    public string Type { get; set; } = "";

    /// <summary>Goblinoid, Demon...: one of the editable monster subtypes. Empty when there is none.</summary>
    public string Subtype { get; set; } = "";

    public string Alignment { get; set; } = "";

    /// <summary>The armor class of the first <see cref="ArmorClassEntry"/>, kept here for lists and sorting.</summary>
    public int ArmorClass { get; set; }

    public int HitPoints { get; set; }

    /// <summary>e.g. "2d6" or "18d10 + 36".</summary>
    public string HitDice { get; set; } = "";

    public decimal ChallengeRating { get; set; }

    /// <summary>
    /// 0 means "from the challenge rating" (<see cref="Rules.ProficiencyBonus.ForChallengeRating"/>); any other value
    /// overrides it.
    /// </summary>
    public int ProficiencyBonus { get; set; }

    /// <summary>Legendary actions per round; 0 means the usual 3.</summary>
    public int LegendaryActionCount { get; set; }

    /// <summary>Text shown above the lair actions ("On initiative count 20 (losing initiative ties)...").</summary>
    public string LairActionsIntro { get; set; } = "";

    /// <summary>Regional effects around the creature's lair, one per line.</summary>
    public string RegionalEffects { get; set; } = "";

    /// <summary>Comma-separated languages ("Common, Draconic").</summary>
    public string Languages { get; set; } = "";

    /// <summary>Comma-separated conditions the monster is immune to.</summary>
    public string ConditionImmunities { get; set; } = "";

    /// <summary>Book the monster comes from ("MM", "VGM"); empty for a monster made in DM Tools.</summary>
    public string Source { get; set; } = "";

    /// <summary>
    /// The speeds as text, from monsters made before speeds were structured (<see cref="MonsterSpeed"/>). Kept to read
    /// old data; <see cref="Text.SpeedText"/> turns it into speeds.
    /// </summary>
    public string Speed { get; set; } = "";

    /// <summary>The senses as text, from before senses were structured (<see cref="MonsterSense"/>).</summary>
    public string Senses { get; set; } = "";

    /// <summary>Damage vulnerabilities as text, from before damage modifiers were structured (<see cref="DamageModifier"/>).</summary>
    public string DamageVulnerabilities { get; set; } = "";

    /// <summary>Damage resistances as text, from before damage modifiers were structured.</summary>
    public string DamageResistances { get; set; } = "";

    /// <summary>Damage immunities as text, from before damage modifiers were structured.</summary>
    public string DamageImmunities { get; set; } = "";
}
