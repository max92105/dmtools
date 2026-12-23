using DMTools.Domain.Rules;

namespace DMTools.Domain.Spells;

/// <summary>A spell, imported from the books (used to fill spell scrolls in the loot generator).</summary>
public sealed class Spell : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    public string Source { get; set; } = "";

    /// <summary>0 for a cantrip.</summary>
    public int Level { get; set; }

    /// <summary>Abjuration, Conjuration, Evocation...</summary>
    public string School { get; set; } = "";

    public bool Ritual { get; set; }

    public bool Concentration { get; set; }

    public string CastingTime { get; set; } = "";

    public string Range { get; set; } = "";

    public string Components { get; set; } = "";

    public string Duration { get; set; } = "";

    /// <summary>The classes that have the spell on their list: "Sorcerer, Wizard".</summary>
    public string Classes { get; set; } = "";

    public string Description { get; set; } = "";

    /// <summary>"Cantrip", "1st level"...</summary>
    public static string LevelText(int level) => level == 0 ? "Cantrip" : Ordinal.Of(level) + " level";

    /// <summary>"Evocation cantrip", "3rd-level evocation (ritual)".</summary>
    public string LevelAndSchoolText()
    {
        string levelAndSchool = Level == 0
            ? School + " cantrip"
            : Ordinal.Of(Level) + "-level " + School.ToLowerInvariant();
        return levelAndSchool.Trim() + (Ritual ? " (ritual)" : "");
    }
}
