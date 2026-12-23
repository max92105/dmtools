namespace DMTools.Domain.Feats;

/// <summary>A feat, imported from the books or homebrew.</summary>
public sealed class Feat : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    /// <summary>Book the feat comes from ("PHB", "XGE"...), or "Homebrew".</summary>
    public string Source { get; set; } = "";

    /// <summary>"Dexterity 13 or higher", "Elf or Half-Elf"... Empty when there is none.</summary>
    public string Prerequisite { get; set; } = "";

    /// <summary>"+1 Constitution", "+1 to Strength or Dexterity"... Empty when there is none.</summary>
    public string AbilityIncrease { get; set; } = "";

    public string Description { get; set; } = "";
}
